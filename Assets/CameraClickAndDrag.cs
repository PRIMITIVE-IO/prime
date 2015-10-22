using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.IO;

public class CameraClickAndDrag : MonoBehaviour {

    Vector3 originalPos;
    float originalSize;
    public float panSpeed;
    public float zoomSpeed;

    bool lastPaused = false;

	// Use this for initialization
	void Start ()
    {
	
	}

    // Update is called once per frame
    void Update()
    {
        if (Settings.paused)
        {
            //click and drag
            if (Input.GetMouseButton(0))
            {
                //why does it zoom in/out when I click?
                float x = Input.GetAxis("Mouse X") * panSpeed * transform.position.y;
                float y = Input.GetAxis("Mouse Y") * panSpeed * transform.position.y;
                transform.Translate(-x, -y, 0);
            }

            //zoom
            if ((Input.GetAxis("Mouse ScrollWheel") > 0)) // in
            {
                transform.position = new Vector3(transform.position.x, transform.position.y - 0.5f * zoomSpeed, transform.position.z);
            }

            if ((Input.GetAxis("Mouse ScrollWheel") < 0)) // out
            {
                transform.position = new Vector3(transform.position.x, transform.position.y + 0.5f * zoomSpeed, transform.position.z);
            }

            lastPaused = true;
        }
        else
        {
            if (lastPaused)
            {
                transform.position = originalPos;
                GetComponent<Camera>().orthographicSize = originalSize;
                lastPaused = false;
            }
            else
            {
                originalPos = transform.position;
                originalSize = GetComponent<Camera>().orthographicSize;
            }

        }
	}
}