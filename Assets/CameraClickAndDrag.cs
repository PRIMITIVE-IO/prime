using System.Collections;
using Function;
using UnityEngine;
using UnityEngine.InputSystem;

public class CameraClickAndDrag : MonoBehaviour
{
    // persistent;
    public PrimeEnv primeEnv;

    // play/pause vars;
    Vector3 originalPos;
    Quaternion originalRot;
    float originalSize;
    public float panSpeed;
    public float zoomSpeed;
    bool lastPaused;

    // ref vars;
//    Vector3 overheadPos;
    float camY = 0f;

    // ACTION Functions;
    public IEnumerator ZoomTo(GameObject target, int passCD)
    {
        if (Settings.vrMode)
            yield break; // disable zoom function;

        // animate; 
        for (int ii = passCD; ii > 1; ii--)
        {
            Zoomer(target, 1f / ii);
            // yield return new WaitForFixedUpdate();
            yield return null;
        }

        // on complete;
        Zoomer(target, 1f);
    }

    void Zoomer(GameObject zoomTarget, float lerp)
    {
        // every call checks for updated position of target;
        Vector3 zoomPos = new();
        Quaternion zoomQ = Quaternion.identity;
        float orthS = 100f * Settings.globalScale;
        switch (zoomTarget.tag)
        {
            case "FUNCTDECL":
                Vector3 center = Vector3.Lerp(zoomTarget.GetComponent<FunctionDeclGC>().ioFunct.transform.position,
                    zoomTarget.transform.position, .4f);
                zoomPos = new Vector3(center.x, center.y + 100f * Settings.globalScale, center.z);
                zoomQ = Quaternion.Euler(new Vector3(90f, 0f, -zoomTarget.transform.eulerAngles.y - 90f));
                break;
            case "OBJECT":
                zoomPos = new Vector3(zoomTarget.transform.position.x,
                    zoomTarget.transform.position.y + 200f * Settings.globalScale, zoomTarget.transform.position.z);
                zoomQ = Quaternion.Euler(new Vector3(90f, 0f, -zoomTarget.transform.eulerAngles.y));
                break;
            case "DATA":
                zoomPos = new Vector3(zoomTarget.transform.position.x,
                    zoomTarget.transform.position.y + 50f * Settings.globalScale, zoomTarget.transform.position.z);
                zoomQ = Quaternion.Euler(new Vector3(90f, 0f, -zoomTarget.transform.eulerAngles.y));
                break;
            case "main":
                //  zoomPos = overheadPos;
                zoomQ = Quaternion.Euler(new Vector3(90f, 0f, 0f));
                break;
            default:
                //   zoomPos = overheadPos;
                zoomQ = Quaternion.Euler(new Vector3(90f, camY, 0f));
                // orthS = main.program.pgc.objStack[0].bigH - 70f * Settings.globalScale;
                break;
        }

        transform.position = Vector3.Lerp(transform.position, zoomPos, lerp);
        transform.rotation = Quaternion.Lerp(transform.rotation, zoomQ, lerp);

        GetComponent<Camera>().orthographicSize = Mathf.Lerp(GetComponent<Camera>().orthographicSize, orthS, lerp);
    }

    public void SetOverheadPos()
    {
        //    overheadPos = new Vector3(0f, Mathf.Pow(main.program.pgc.objStack[0].bigH, 1.01f) * 1.4f, main.program.pgc.objStack[0].aveZ);
    }

    // Update;
    void Update()
    {
        if (Settings.paused)
        {
            //click and drag
            if (Mouse.current.leftButton.isPressed)
            {
                //why does it zoom in/out when I click?
                float x = Input.GetAxis("Mouse X") * panSpeed * transform.position.y;
                float y = Input.GetAxis("Mouse Y") * panSpeed * transform.position.y;
                transform.Translate(-x, -y, 0);
            }

            if (Mouse.current.rightButton.isPressed)
            {
                float rx = Input.GetAxis("Mouse X") * panSpeed * transform.position.y;
                float ry = Input.GetAxis("Mouse Y") * panSpeed * transform.position.y;
                transform.Rotate(-ry, rx, 0f);
            }

            //zoom
            if (Mouse.current.scroll.ReadValue().y > 0)
            {
                // in
                transform.GetComponent<Camera>().orthographicSize -= 10f * Settings.globalScale;
                //  transform.position = new Vector3(transform.position.x, transform.position.y - 0.5f * zoomSpeed, transform.position.z);
            }

            if (Mouse.current.scroll.ReadValue().y < 0)
            {
                // out
                transform.GetComponent<Camera>().orthographicSize += 10f * Settings.globalScale;
                //   transform.position = new Vector3(transform.position.x, transform.position.y + 0.5f * zoomSpeed, transform.position.z);
            }

            lastPaused = true;
        }
        else
        {
            if (lastPaused)
            {
                transform.position = originalPos;
                transform.rotation = originalRot;
                GetComponent<Camera>().orthographicSize = originalSize;
                lastPaused = false;
            }
            else
            {
                originalPos = transform.position;
                originalRot = transform.rotation;
                originalSize = GetComponent<Camera>().orthographicSize;
            }
        }
    }
}