using UnityEngine;
using Unity.XR.CoreUtils;
using System.Collections.Generic;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;
using UnityEngine.InputSystem;

namespace Portals {
    [RequireComponent(typeof(XROrigin))]
    public class XRPortalTraveller : PortalTraveller {
        XROrigin xrOrigin;
        Transform cameraTransform;

        public List<GameObject> cloneableObjects = new List<GameObject>();
        private List<GameObject> clonedObjects = new List<GameObject>();

        public override Vector3 position {
            get {
                return cameraTransform.position;
            }
        }

        protected override void Awake() {
            xrOrigin = GetComponent<XROrigin>();
            cameraTransform = xrOrigin.Camera.transform;
            ValidCloneBehaviours.Add(typeof(ControllerAnimator));
        }

        private void OnEnable() {
            InputSystem.onAfterUpdate += UpdateCallback;
        }

        private void OnDisable() {
            InputSystem.onAfterUpdate -= UpdateCallback;
        }

        public override void EnterPortalThreshold(Portal portal) {
            lastPosition = position;
            activePortal = portal;
            if (enableClone && clonedObjects.Count == 0) CreateClone();
        }

        // It's a bad idea to clone the XROrigin
        // It's better to clone only the visible parts of the structure
        // The cloneableObjects contain the left and right controller visuals
        protected override void CreateClone() {
            if (clonedObjects.Count == 0) {
                foreach (var o in cloneableObjects) {
                    var c = Instantiate(o);
                    c.tag = "Untagged";
                    // c.transform.parent = o.transform.parent;
                    c.transform.localScale = o.transform.localScale;
                    DestroyBehaviours(c);
                    clonedObjects.Add(c);
                }
            }
        }

        public override void ExitPortalThreshold() {
            foreach (var o in clonedObjects) {
                Destroy(o);
            }
            clonedObjects.Clear();
            activePortal = null;
        }

        void UpdateCallback() {
            if (clonedObjects.Count == 0) return;
            for (int i=0; i<cloneableObjects.Count; i++) {
                var o = cloneableObjects[i];
                var c = clonedObjects[i];
                activePortal.TeleportTransform(c.transform, o.transform);
            }
        }

        public override void Teleport(Portal portal) {
            Vector3 targetPosition = portal.TeleportPoint(cameraTransform.position);
            Vector3 cameraForward = portal.TeleportVector(cameraTransform.forward);
            Vector3 originForward = portal.TeleportVector(xrOrigin.transform.forward);
            xrOrigin.MoveCameraToWorldLocation(targetPosition);
            xrOrigin.MatchOriginUpCameraForward(xrOrigin.transform.up, cameraForward);
            xrOrigin.MatchOriginUpOriginForward(xrOrigin.transform.up, originForward);
        }
    }
}
