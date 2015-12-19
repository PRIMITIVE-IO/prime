using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.IO;

public class CameraClickAndDrag : MonoBehaviour {

    Vector3 originalPos;
    Quaternion originalRot;
    float originalSize;
    public float panSpeed;
    public float zoomSpeed;

    bool lastPaused = false;

    // Update is called once per frame
    void Update() {
        if (Settings.paused) {
            //click and drag
            if (Input.GetMouseButton(0)) {
                //why does it zoom in/out when I click?
                float x = Input.GetAxis("Mouse X") * panSpeed * transform.position.y;
                float y = Input.GetAxis("Mouse Y") * panSpeed * transform.position.y;
                transform.Translate(-x, -y, 0);
            }

            if (Input.GetMouseButton(1)) {
                float rx = Input.GetAxis("Mouse X") * panSpeed * transform.position.y;
                float ry = Input.GetAxis("Mouse Y") * panSpeed * transform.position.y;
                transform.Rotate(-ry, rx, 0f);
            }

            //zoom
            if ((Input.GetAxis("Mouse ScrollWheel") > 0)) {// in
                transform.GetComponent<Camera>().orthographicSize -= 10f;
              //  transform.position = new Vector3(transform.position.x, transform.position.y - 0.5f * zoomSpeed, transform.position.z);
            }
            if ((Input.GetAxis("Mouse ScrollWheel") < 0)) { // out
                transform.GetComponent<Camera>().orthographicSize += 10f;
             //   transform.position = new Vector3(transform.position.x, transform.position.y + 0.5f * zoomSpeed, transform.position.z);
            }
            lastPaused = true;
        }
        else {
            if (lastPaused) {
                transform.position = originalPos;
                transform.rotation = originalRot;
                GetComponent<Camera>().orthographicSize = originalSize;
                lastPaused = false;
            }
            else {
                originalPos = transform.position;
                originalRot = transform.rotation;
                originalSize = GetComponent<Camera>().orthographicSize;
            }

        }
    }
}