using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class BoundingBox : MonoBehaviour {
    public List<BoundingBox> collisionList = new List<BoundingBox>();
    public Renderer rend;

    void Awake() {
        gameObject.GetComponent<BoxCollider>().isTrigger = true;
        Rigidbody rb = gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rend = GetComponent<Renderer>();
    }

    void OnTriggerEnter(Collider collider) {
        if (collider.gameObject.name == "BoundingBox") {
            collisionList.Add(collider.gameObject.GetComponent<BoundingBox>());
        }
    }

    void OnTriggerExit(Collider collider) {
        if (collider.gameObject.name == "BoundingBox") {
            if (collisionList.Contains(collider.gameObject.GetComponent<BoundingBox>())) {
                collisionList.Remove(collider.gameObject.GetComponent<BoundingBox>());
            }
        }
    }
}
