using UnityEngine;
using UnityEngine.Assertions;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Portals {
    public class Portal : MonoBehaviour {

        #region StaticMembers

        private static List<int> usedPortalIds = new List<int>();

        private static int AssignPortalId() {
            for (int id=1; id<255; id++) {
                if (!usedPortalIds.Contains(id)) {
                    usedPortalIds.Add(id);
                    return id;
                }
            }

            return 0;
        }

        private static void ReleasePortalId(int id) {
            usedPortalIds.Remove(id);
        }

        #endregion

        #region Settings

        public Portal linkedPortal;

        // Control whether portal if free standing (both sides of portal are visible)
        public bool freeStanding = false;

        public List<GameObject> ignoredObjects;

        #endregion

        #region Events

        void Awake() {
            Assert.IsNotNull(linkedPortal, "Linked portal is not set.");
            mainCamera = Camera.main;
            portalCamera = GetComponentInChildren<Camera>();
            screen = GetComponentInChildren<MeshRenderer>();
            screenOffset = screen.transform.parent;
        }

        void OnValidate() {
            if (linkedPortal == this) linkedPortal = null;
            if (linkedPortal == null) return;
            linkedPortal.linkedPortal = this;
        }

        void Start() {
            var collider = GetComponent<BoxCollider>();
            Vector3 newSize = collider.size;
            newSize.x = screenOffset.transform.localScale.x;
            newSize.y = screenOffset.transform.localScale.y;
            collider.size = newSize;
        }

        void OnEnable() {
            // Add portal camera to main camera stack if it's not already added
            var cameraData = Camera.main.GetUniversalAdditionalCameraData();
            cameraData.cameraStack.Add(portalCamera);

            // Add function BeginPortalRender to run before rendering camera
            RenderPipelineManager.beginCameraRendering += BeginPortalRender;

            portalId = AssignPortalId();
        }

        void OnDisable() {
            // Remove portal camera from stack
            if (Camera.main) {
                var cameraData = Camera.main.GetUniversalAdditionalCameraData();
                cameraData.cameraStack.Remove(portalCamera);
            }

            // Remove BeginPortalRender from pipeline
            RenderPipelineManager.beginCameraRendering -= BeginPortalRender;

            ReleasePortalId(portalId);
        }

        void OnTriggerEnter(Collider other) {
            var traveller = other.GetComponent<PortalTraveller>();
            if (traveller) OnTravellerEnter(traveller);
        }

        void OnTriggerExit(Collider other) {
            var traveller = other.GetComponent<PortalTraveller>();
            if (traveller) OnTravellerExit(traveller);
        }

        void LateUpdate() {
            HandleTravellers();
            ShouldRender();
        }

        #endregion

        #region Properties

        private bool containsPlayer = false;

        /// <summary>
        /// Matrix which transforms world space coordinates to the other side of the portal.
        /// </summary>
        public Matrix4x4 TeleportMatrix {
            get {
                Matrix4x4 m = transform.worldToLocalMatrix; // Transform from world space to portal space
                m = Matrix4x4.Rotate(Quaternion.AngleAxis(180, Vector3.up)) * m; // Rotate 180 degrees around the up axis
                m = linkedPortal.transform.localToWorldMatrix * m; // Transform from linked portal space to world space
                return m;
            }
        }

        /// <summary>
        /// Returns the portal's teleportation plane.
        /// </summary>
        public Plane TeleportationPlane {
            get {
                return new Plane(transform.forward, transform.position);
            }
        }

        /// <summary>
        /// Returns the portal's clip plane.
        /// </summary>
        public Plane ClipPlane {
            get {
                // The screen offset defines the clip plane of the portal.
                // One portal may have a different screen offset than its linked portal
                // so each portal should define its own clip plane.
                // Teleport the screen offset to the linked portal in order to get the correct position
                var position = TeleportPoint(screenOffset.position);
                var forward = linkedPortal.transform.forward;
                return new Plane(forward, position);
            }
        }

        public int portalId { get; private set; }

        #endregion

        #region Teleportation

        private HashSet<PortalTraveller> travellers = new HashSet<PortalTraveller>();

        internal void OnTravellerEnter(PortalTraveller traveller) {
            if (traveller.tag == "Player") {
                containsPlayer = true;
                DisableRenderers();
            }
            DisableColliders();
            linkedPortal.DisableColliders();

            if (!linkedPortal.enabled) linkedPortal.enabled = true;
            travellers.Add(traveller);
            PositionScreen(true);
            traveller.EnterPortalThreshold(this);
        }

        internal void OnTravellerExit(PortalTraveller traveller, bool crossOver=false) {
            if (traveller.tag == "Player") {
                containsPlayer = false;
                EnableRenderers();
            }
            EnableColliders();
            linkedPortal.EnableColliders();

            travellers.Remove(traveller);
            PositionScreen(true);
            if (!crossOver) {
                traveller.ExitPortalThreshold();
                // Traveller is leaving portal pair so we can "safely" disable the linked portal
                linkedPortal.enabled = false;
            }
        }

        /// <summary>
        /// Teleports a point through the portal.
        /// </summary>
        /// <param name="point"/></param>
        /// <returns>Vector3 of the output point</returns>
        public Vector3 TeleportPoint(Vector3 point) {
            return TeleportMatrix.MultiplyPoint3x4(point);
        }

        /// <summary>
        /// Teleports a directional vector through the portal.
        /// </summary>
        /// <param name="vector"></param>
        /// <returns>Vector3 of the output direction</returns>
        public Vector3 TeleportVector(Vector3 vector) {
            return TeleportMatrix.MultiplyVector(vector);
        }

        /// <summary>
        /// Teleports a rotation through the portal.
        /// </summary>
        /// <param name="rotation"></param>
        /// <returns>Quaternion of the output rotation</returns>
        public Quaternion TeleportRotation(Quaternion rotation) {
            Quaternion teleportRotation = linkedPortal.transform.rotation * Quaternion.Euler(0, 180, 0) * Quaternion.Inverse(this.transform.rotation);
            return teleportRotation * rotation;
        }

        /// <summary>
        /// Returns a Vector3 that has been scaled by the difference in scale of the entrance portal and the exit portal.
        /// </summary>
        /// <param name="scale"></param>
        /// <returns>Vector3 of the output scale</returns>
        public Vector3 TeleportScale(Vector3 scale) {
            return scale;
            // Vector3 pScale = PortalScale;
            // return new Vector3(scale.x * pScale.x, scale.y * pScale.y, scale.z * pScale.z);
        }

        /// <summary>
        /// Teleports a transform based on the reference transform's position, rotation, and scale.
        /// </summary>
        /// <param name="target"></param>
        /// <param name="reference"></param>
        public void TeleportTransform(Transform target, Transform reference) {
            var m = reference.localToWorldMatrix;
            m = TeleportMatrix * m;
            target.SetPositionAndRotation(m.GetColumn(3), m.rotation);
        }

        /// <summary>
        /// Teleports a transform.
        /// </summary>
        /// <param name="target"></param>
        public void TeleportTransform(Transform target) {
            var m = target.localToWorldMatrix;
            m = TeleportMatrix * m;
            target.SetPositionAndRotation(m.GetColumn(3), m.rotation);
        }

        /// <summary>
        /// Returns if a traveller should be teleported.
        /// <summary>
        /// <param name="traveller"></param>
        /// <returns>True if traveller should teleport otherwise False</returns>
        private bool ShouldTeleport(PortalTraveller traveller) {
            return !this.TeleportationPlane.SameSide(traveller.position, traveller.lastPosition);
        }

        /// <summary>
        /// Routine to handle any object that wants to travel through the portal.
        /// <summary>
        private void HandleTravellers() {
            foreach (var traveller in travellers.ToArray()) {
                if (ShouldTeleport(traveller)) {
                    OnTravellerExit(traveller, true);
                    traveller.Teleport(this);
                    linkedPortal.OnTravellerEnter(traveller);
                }
                traveller.UpdateLastPosition();
            }
        }

        #endregion

        #region Rendering

        private MeshRenderer screen;
        private Transform screenOffset;
        private Camera portalCamera, mainCamera;

        private void ShouldRender() {
            bool render = screen.isVisible;
            render |= containsPlayer;
            render |= linkedPortal.containsPlayer;
            portalCamera.enabled = render;
        }

        /// <summary>
        /// Sets the position, rotation and scale of the portal screen to avoid artifacts and clipping.
        /// </summary>
        private void PositionScreen(bool ignorePlayer=false) {
            Transform screenT = screen.transform;
            float screenThickness;
            bool camInFrontOfPortal = this.TeleportationPlane.GetSide(mainCamera.transform.position);

            // Calculate distance to main camera near clip plane corner
            float halfHeight = mainCamera.nearClipPlane * Mathf.Tan(mainCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float halfWidth = halfHeight * mainCamera.aspect;
            float distToNearClipPlaneCorner = new Vector3(halfWidth, halfHeight, mainCamera.nearClipPlane).magnitude;

            // We can assume that if the portal contains the player, then it is viewed head on and the player is about to cross the portal
            if (containsPlayer && !ignorePlayer) {
                // Give screen thickness in order to avoid clipping when passing through
                // Use the distance to near clip plane corner as that is the farthest distance that could get clipped
                screenThickness = mainCamera.stereoSeparation/2 + distToNearClipPlaneCorner * 2;
            }
            else {
                // Make screen flat in order to not create artifacts when viewed from the side
                screenThickness = 0f;
            }

            // Rotate screen so that it faces the player only if the portal is free standing
            if (freeStanding) {
                var newRotation = screenT.localEulerAngles;
                newRotation.y = camInFrontOfPortal ? 0.0f : 180.0f;
                screenT.localEulerAngles = newRotation;
            }

            screenT.localScale = new Vector3(screenT.localScale.x, screenT.localScale.y, screenThickness);
        }

        /// <summary>
        /// Prepare the portal camera.
        /// Position camera at the linked portal.
        /// Copy the main camera's projection matrix.
        /// </summary>
        private void PrepareCamera() {
            portalCamera.projectionMatrix = mainCamera.projectionMatrix;
            TeleportTransform(portalCamera.transform, mainCamera.transform);
        }

        /// <summary>
        /// Send portal clip plane to custom shader
        /// Any fragment behind the clip plane will be discarded
        /// </summary>
        private void SetClipPlane() {
            Plane clipPlane = ClipPlane;
            Vector4 clipPlaneVector = new Vector4(clipPlane.normal.x, clipPlane.normal.y, clipPlane.normal.z, clipPlane.distance);
            Shader.SetGlobalVector("_PortalClipPlane", clipPlaneVector);
        }

        /// <summary>
        /// Setup portal camera for rendering
        /// </summary>
        private void BeginPortalRender(ScriptableRenderContext context, Camera camera) {
            if (camera != portalCamera || !Application.isPlaying) return;

            screen.material.SetInteger("_StencilRef", portalId);
            PositionScreen();
            PrepareCamera();
            SetClipPlane();
        }

        #endregion

        #region IgnoredObjects

        protected void EnableObjects() {
            EnableColliders();
            EnableRenderers();
        }

        protected void EnableRenderers() {
            ignoredObjects.ForEach(o => {
                var renderers = o.GetComponentsInChildren<MeshRenderer>();
                foreach (var r in renderers) {
                    r.enabled = true;
                }
            });
        }

        protected void EnableColliders() {
            ignoredObjects.ForEach(o => {
                var colliders = o.GetComponentsInChildren<Collider>();
                foreach (var c in colliders) {
                    c.enabled = true;
                }
            });
        }

        protected void DisableObjects() {
            DisableColliders();
            DisableRenderers();
        }

        protected void DisableRenderers() {
            ignoredObjects.ForEach(o => {
                var renderers = o.GetComponentsInChildren<MeshRenderer>();
                foreach (var r in renderers) {
                    r.enabled = false;
                }
            });
        }

        protected void DisableColliders() {
            ignoredObjects.ForEach(o => {
                var colliders = o.GetComponentsInChildren<Collider>();
                foreach (var c in colliders) {
                    c.enabled = false;
                }
            });
        }

        #endregion
    }
}
