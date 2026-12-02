using System;
using System.Collections.Generic;
using UnityEngine;

namespace Portals {
    [RequireComponent(typeof(Collider))]
    public class PortalTraveller : MonoBehaviour {
        public bool enableClone = false;

        public Vector3 lastPosition { get; protected set; }
        public virtual Vector3 position {
            get {
                return transform.position;
            }
        }

        public void UpdateLastPosition() {
            lastPosition = position;
        }

        Rigidbody rb;

        public GameObject clone { get; protected set; } // Pointer to clone object

        protected Portal activePortal;

        protected static List<Type> ValidCloneBehaviours = new List<Type>() {
            typeof(Animator),
            typeof(MeshFilter),
            typeof(MeshRenderer),
            typeof(SkinnedMeshRenderer),
        };

        protected virtual void Awake() {
            rb = GetComponent<Rigidbody>();
        }

        void LateUpdate() {
            if (!clone) return;
            activePortal.TeleportTransform(clone.transform, transform);
        }

        public virtual void Teleport(Portal portal) {
            portal.TeleportTransform(transform);
            if (!rb || rb.isKinematic) return;
            rb.linearVelocity = portal.TeleportVector(rb.linearVelocity);
            Physics.SyncTransforms();
        }

        /// <summary>
        /// Called when traveller first touches portal
        /// </summary>
        /// <param name="portal"></param>
        public virtual void EnterPortalThreshold(Portal portal) {
            lastPosition = position;
            activePortal = portal;
            if (!clone && enableClone) CreateClone();
        }

        /// <summary>
        /// Called once no longer touching portal (excluding when teleporting)
        /// </summary>
        public virtual void ExitPortalThreshold() {
            if (clone) {
                Destroy(clone);
                clone = null;
            }
            activePortal = null;
        }

        protected virtual void CreateClone() {
            clone = Instantiate(this.gameObject);
            clone.tag = "Untagged";
            clone.transform.parent = transform.parent;
            clone.transform.localScale = transform.localScale;
            DestroyBehaviours(clone);
        }

        protected void DestroyBehaviours(GameObject obj) {
            Behaviour[] allBehaviours = obj.GetComponents<Behaviour>();
            foreach (Behaviour behaviour in allBehaviours) {
                if (behaviour.GetType() == typeof(Camera)) {
                    Destroy(obj);
                    return;
                }
                if (!ValidCloneBehaviours.Contains(behaviour.GetType()))
                    Destroy(behaviour);
            }

            foreach (Transform child in obj.transform) {
                DestroyBehaviours(child.gameObject);
            }
        }
    }
}
