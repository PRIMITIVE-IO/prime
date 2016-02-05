using UnityEngine;
//using System.Collections;
using System;
using System.Collections.Generic;

public class ViveInput : MonoBehaviour {

    // state vars;
    Main main;
    private bool useVive;

    Ray ray;
    RaycastHit hit;
    float rayLength = 200f * Settings.globalScale;

    // Persistent Objects - diU;
    public GameObject noLeftGripText, leftGripText;
    public GameObject leftController, rightController;
    GameObject leftRay, rightRay;
    private SteamVR_TrackedObject leftTracker, rightTracker;

    // Position Vars;
    private Vector2 leftPreviousTouch = new Vector2();
    private Vector2 rightPreviousTouch = new Vector2();
    private float leftXTouchDist, leftYTouchDist, rightXTouchDist, rightYTouchDist;
    const float LEFTXTRIGGERDIST = 0.25f;
    const float RIGHTXTRIGGERDIST = 0.75f;
    const float RIGHTYTRIGGERDIST = 0.3f;

    // index vars;
    private int leftContIdx = -1;
    private int rightContIdx = -1;

    // Buttons;
    const Valve.VR.EVRButtonId trigger = Valve.VR.EVRButtonId.k_EButton_SteamVR_Trigger;
    const Valve.VR.EVRButtonId touchAxis = Valve.VR.EVRButtonId.k_EButton_Axis0;
    const Valve.VR.EVRButtonId touchPress = Valve.VR.EVRButtonId.k_EButton_SteamVR_Touchpad;
    const Valve.VR.EVRButtonId grip = Valve.VR.EVRButtonId.k_EButton_Grip;
    const Valve.VR.EVRButtonId redButton = Valve.VR.EVRButtonId.k_EButton_ApplicationMenu;

    // INIT;
    void Start() {
        main = GameObject.FindGameObjectWithTag("MAIN").GetComponent<Main>();
        useVive = Settings.VIVE;
        if (!useVive)
            return;

        //listen for vive controllers
        SteamVR_Utils.Event.Listen("device_connected", OnDeviceConnected);
        leftTracker = leftController.GetComponent<SteamVR_TrackedObject>();
        rightTracker = rightController.GetComponent<SteamVR_TrackedObject>();
        CheckConnectedDevices();

        float rayLW = .5f * Settings.globalScale;

        leftRay = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        leftRay.transform.SetParent(main.transform, false);
        leftRay.transform.localScale = new Vector3(rayLW, rayLength, rayLW);
        leftRay.SetActive(false);


        rightRay = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        rightRay.transform.SetParent(main.transform, false);
        rightRay.transform.localScale = new Vector3(rayLW, rayLength, rayLW);
        rightRay.SetActive(false);
    }

    void OnDeviceConnected(params object[] args) {
        var i = (int)args[0];
        //  var connected = (bool)args[1];
        CheckAndSetMonoBehaviourIdx(i);
    }

    void CheckAndSetMonoBehaviourIdx(int i) {
        var vr = SteamVR.instance;
        if (vr.hmd.GetTrackedDeviceClass((uint)i) == Valve.VR.ETrackedDeviceClass.Controller) {
            if (rightContIdx == -1)
                rightContIdx = i; //(int)rightTracker.index;
            else if (leftContIdx == -1)
                if (rightContIdx == (int)rightTracker.index)
                    leftContIdx = i;
                else {
                    leftContIdx = rightContIdx;
                    rightContIdx = i;
                }
        }
    }

    void CheckConnectedDevices() {
        var vr = SteamVR.instance;
        for (int i = 0; i < 42; i++)
            if (vr.hmd.IsTrackedDeviceConnected((uint)i))
                CheckAndSetMonoBehaviourIdx(i);

    }

    void Raycast(Transform passMonoBehaviour, GameObject rayGO) {
        ray = new Ray(passMonoBehaviour.position, passMonoBehaviour.TransformDirection(Vector3.forward));

        rayGO.transform.position = passMonoBehaviour.position;
        rayGO.transform.rotation = passMonoBehaviour.rotation;
        rayGO.transform.Rotate(Vector3.right * 90f);
        rayGO.transform.Translate(Vector3.up * rayLength);

        if (Physics.Raycast(ray, out hit, rayLength)) {
            if (hit.transform.tag == "BOUNDINGBOX")
                main.HoverHighlight(hit.transform.gameObject); // highlight target;
        }
        else {
            if (main.hovTarget) {
                // ray has passed out of hov Target -> de-highlight;                
                int resetState = 1;
                if (main.hovTarget.parentFunctCont.inactive)
                    resetState = 3;
                main.program.LC.Highlight(main.hovTarget.parentFunctCont, resetState);
                main.hovTarget = null;
            }
        }
    }

    // Handlers;
    void HandleMonoBehaviourButtons() {
        //LEFT HAND;
        if (leftContIdx >= 0 && leftTracker.isValid) {
            var leftInput = SteamVR_Controller.Input(leftContIdx);

            //left trigger
            if (leftInput.GetPressDown(trigger)) {
                leftRay.SetActive(true);
            }
            else if (leftInput.GetPress(trigger)) {
                Raycast(leftController.transform, leftRay);
            }
            else if (leftInput.GetPressUp(trigger)) {
                leftRay.SetActive(false);
            }

            //left grip
            if (leftInput.GetPressDown(grip)) {

            }
            else if (leftInput.GetPress(grip)) {

            }
            else if (leftInput.GetPressUp(grip)) {

            }

            //left touch
            if (leftInput.GetTouchDown(touchPress)) {
                leftPreviousTouch = leftInput.GetAxis(touchAxis);
                leftXTouchDist = 0;
                leftYTouchDist = 0;
            }
            else if (leftInput.GetTouch(touchPress)) {
                Vector2 touchPos = leftInput.GetAxis(touchAxis);
                Vector2 dist = touchPos - leftPreviousTouch;

                if (Mathf.Abs(dist.x) > Mathf.Abs(dist.y) * 2) {
                    leftXTouchDist += dist.x;

                    if (leftXTouchDist < -LEFTXTRIGGERDIST) {
                        leftXTouchDist += LEFTXTRIGGERDIST;

                        leftInput.TriggerHapticPulse();
                    }
                    else if (leftXTouchDist > LEFTXTRIGGERDIST) {
                        leftXTouchDist -= LEFTXTRIGGERDIST;

                        leftInput.TriggerHapticPulse();
                    }
                }
                else if (Mathf.Abs(dist.y) > Mathf.Abs(dist.x) * 2) {
                    leftYTouchDist += dist.y;
                }

                leftPreviousTouch = touchPos;
            }

            //left press trackpad;
            if (leftInput.GetPressDown(touchPress)) {

            }

            //left red button
            if (leftInput.GetPressDown(redButton)) {

            }
        }

        // RIGHT HAND;
        if (rightContIdx >= 0 && rightTracker.isValid) {
            var rightInput = SteamVR_Controller.Input(rightContIdx);
            //   bool rightConnected = SteamVR.instance.hmd.IsTrackedDeviceConnected((uint)rightContIdx);

            //right trigger
            if (rightInput.GetPressDown(trigger)) {
                rightRay.SetActive(true);
            }
            else if (rightInput.GetPress(trigger)) {
                Raycast(rightController.transform, rightRay);
            }
            else if (rightInput.GetPressUp(trigger)) {
                rightRay.SetActive(false);
            }

            //right grip
            if (rightInput.GetPressDown(grip)) {

            }
            else if (rightInput.GetPress(grip)) {

            }
            else if (rightInput.GetPressUp(grip)) {

            }


            //right touch
            if (rightInput.GetTouchDown(touchPress)) {
                rightPreviousTouch = rightInput.GetAxis(touchAxis);
                rightXTouchDist = 0;
                rightYTouchDist = 0;
            }
            else if (rightInput.GetTouch(touchPress)) {
                // RIGHT SWIPE;
                Vector2 touchPos = rightInput.GetAxis(touchAxis);
                Vector2 dist = touchPos - rightPreviousTouch;

                if (Mathf.Abs(dist.x) > Mathf.Abs(dist.y) * 2) {
                    rightXTouchDist += dist.x;

                    if (rightXTouchDist > RIGHTXTRIGGERDIST) {
                        // R:swipe left;
                        rightXTouchDist -= RIGHTXTRIGGERDIST;

                        rightInput.TriggerHapticPulse();
                    }
                    else if (rightXTouchDist < -RIGHTXTRIGGERDIST) {
                        // R:swipe right;
                        rightXTouchDist += RIGHTXTRIGGERDIST;

                        rightInput.TriggerHapticPulse();
                    }
                }
                else if (Mathf.Abs(dist.y) > Mathf.Abs(dist.x) * 2) {
                    rightYTouchDist += dist.y;

                    if (rightYTouchDist > RIGHTYTRIGGERDIST) {
                        // R:swipe up;
                        rightYTouchDist -= RIGHTYTRIGGERDIST * 0.66f;

                        rightInput.TriggerHapticPulse();
                    }
                    else if (rightYTouchDist < -RIGHTYTRIGGERDIST) {
                        // R:swipe down;
                        rightYTouchDist += RIGHTYTRIGGERDIST * 0.66f;

                        rightInput.TriggerHapticPulse();
                    }
                }

                rightPreviousTouch = touchPos;
            }

            //right touch press
            if (rightInput.GetPressDown(touchPress)) {

            }

            //right red button
            if (rightInput.GetPressDown(redButton)) {

            }

        }
    }

    // Update;
    void Update() {
        //handle inputs
        if (useVive)
            HandleMonoBehaviourButtons();

    }


}