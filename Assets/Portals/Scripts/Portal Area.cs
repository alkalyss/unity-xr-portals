using UnityEngine;
using System.Collections.Generic;
using Portals;

public class PortalArea : MonoBehaviour {

    private List<Portal> portals = new List<Portal>();

    void Awake() {
        portals.AddRange(GetComponentsInChildren<Portal>());
    }

    void OnTriggerStay(Collider other) {
        if (other.tag == "Player") {
            portals.ForEach(p => p.enabled = true);
        }
    }

    void OnTriggerExit(Collider other) {
        if (other.tag == "Player") {
            portals.ForEach(p => p.enabled = false);
        }
    }
}
