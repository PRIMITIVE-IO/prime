using UnityEngine;
using System.Collections;
using System;
using System.Collections.Generic;

public class ViveInput : MonoBehaviour {

    // Persistent Objects - diU;
    public GameObject leftController, rightController;
    private SteamVR_TrackedObject leftTracker, rightTracker;
    PrimeEnv primeEnv;

    Polygon rightLine;
    GameObject arrow;
    Polygon[] arrQ = new Polygon[4];

    // state vars;
    private bool useVive;
    int rightState = 1;
    public float[] movingAve = new float[10] { 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f };
    int currPlace = 0;
    float rPrct = 0f;

    // raycast vars;
    Ray[] rayCone = new Ray[200];
    RaycastHit hit;
    int outCount = 0;
    Transform hovTarget;
    Animation currentAnim;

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
        // Set persistent vars and escape if no VR attached;
        primeEnv = GameObject.FindGameObjectWithTag("PRIMEENV").GetComponent<PrimeEnv>();
        useVive = Settings.VIVE;
        if (!useVive)
            return;

        //listen for vive controllers and assign persistent vars;
        SteamVR_Utils.Event.Listen("device_connected", OnDeviceConnected);
        leftTracker = leftController.GetComponent<SteamVR_TrackedObject>();
        rightTracker = rightController.GetComponent<SteamVR_TrackedObject>();
        CheckConnectedDevices();

        // draw right line;
        rightLine = Items.NewPoly(false);
        rightLine.transform.SetParent(transform, false);
        rightLine.SetState(1, 0);
        rightLine.gameObject.SetActive(false);

        // draw direction arrow;
        NewArrow();
    }

    void NewArrow() {
        // direction arrow for input reference;
        arrow = new GameObject();
        arrow.transform.SetParent(transform, false);
        arrow.name = "Arrow";

        // create arrow segments;
        GameObject seg;
        for (int ii = 0; ii < 3; ii++) {
            seg = GameObject.Instantiate(Shapes.cylinder.gameObject);
            seg.SetActive(true);
            seg.transform.SetParent(arrow.transform, false);
            seg.transform.localScale = new Vector3(.3f * Settings.globalScale, 3f * Settings.globalScale, .3f * Settings.globalScale);

            arrQ[ii] = seg.GetComponent<Polygon>();
            arrQ[ii].rend.material = Settings.transMat;
            arrQ[ii].rend.material.color = new Color(.5f, .5f, .5f, .1f);
        }

        // create arrow head;
        Polygon head = Items.NewPoly(false);
        float d1 = Settings.globalScale * 6f;

        Vector3[] verts = new Vector3[4];
        verts[0] = new Vector3(0f, 0f, d1 * .5f);
        verts[1] = new Vector3(d1 * 1.3f, 0f, 0f);
        verts[2] = new Vector3(0f, 0f, -d1 * .5f);
        verts[3] = new Vector3(d1 * .8f, 0f, 0f);

        int[] ind = new int[6] { 0, 1, 3, 2, 3, 1 };

        head.Extrude(verts, ind, .7f * Settings.globalScale, false);
        head.transform.parent = arrow.transform;
        head.transform.localPosition = new Vector3(0f, 0f, -d1 * .5f);
        head.transform.Rotate(Vector3.forward * 90f);

        head.rend.material = Settings.transMat;
        head.rend.material.color = new Color(.5f, .5f, .5f, .1f);
        arrQ[3] = head;

        arrow.SetActive(false);

    }

    void OnDeviceConnected(params object[] args) {
        int i = (int)args[0];
        //  var connected = (bool)args[1];
        CheckAndSetControllerIdx(i);
    }

    void CheckAndSetControllerIdx(int i) {
        // set indices of controllers;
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
                CheckAndSetControllerIdx(i);

    }

    // DRAW/ANIMATE;
    void RaycastAndDraw() {
        Transform controlTrans = rightController.transform;

        // line up right line with right controller / update handle pt;
        rightLine.transform.position = controlTrans.position;
        rightLine.transform.rotation = controlTrans.rotation;
        rightLine.transform.Translate(controlTrans.forward * .1f * Settings.globalScale);
        Vector3 handlePt = controlTrans.position + controlTrans.forward * .3f;

        if (rightLine.state == 2) // trigger is being held-> continue to draw and reconcile if changed;
            ReconcileAndDraw(controlTrans, handlePt);
        else {
            // Draw new ray cone at controller position and orientation;
            RayCone(controlTrans);

            // Search outward for hit with collider;
            bool newHit = false;
            foreach (Ray ray in rayCone) {
                if (Physics.Raycast(ray, out hit, 4f)) {
                    if (hit.transform.tag == "BOUNDINGBOX" || hit.transform.name == "Point" || hit.transform.tag == "NUCLEUS") {
                        // set new hovTarget;
                        Transform oldHovTarget = hovTarget;
                        if (hit.transform.tag == "BOUNDINGBOX") {
                            IOGC retIO = primeEnv.HoverHighlight(hit.transform.gameObject);
                            if (retIO != null)
                                hovTarget = retIO.transform; // find function for bounding box (old target gets dehighlighted....fix this);
                        }
                        else
                            hovTarget = hit.transform;

                        if (oldHovTarget != hovTarget) {
                            if (oldHovTarget) {
                                // dehighlight old hovTarget;
                                if (oldHovTarget.GetComponent<Nucleus>()) {
                                    Nucleus nuc = oldHovTarget.GetComponent<Nucleus>();
                                    nuc.StartCoroutine(nuc.SetState(1, 0));
                                }
                                else if (oldHovTarget.GetComponent<IOGC>())
                                    oldHovTarget.GetComponent<IOGC>().parentFDGC.Highlight(1);
                            }

                            // position/animate arrow;
                            arrow.SetActive(true);
                            if (hovTarget.GetComponent<IOGC>()) {
                                IOGC hovIO = hovTarget.GetComponent<IOGC>();
                                if (hovIO.parentFDGC.name == "main") {
                                    // position arrow facing up;
                                    arrow.transform.position = hovIO.transform.position;
                                    arrow.transform.rotation = hovIO.transform.rotation;
                                    arrow.transform.Translate(Vector3.up * primeEnv.program.pgc.label.text.preferredWidth * primeEnv.program.pgc.label.GetComponent<RectTransform>().localScale.x);
                                }
                            }
                            else if (hit.transform.tag == "NUCLEUS") {
                                // position arrow pulling out;
                                Nucleus nuc = hit.transform.GetComponent<Nucleus>();
                                arrow.transform.position = nuc.transform.position;
                                arrow.transform.rotation = nuc.parentObj.transform.rotation;
                                arrow.transform.Rotate(Vector3.right * -90f);
                                arrow.transform.Translate(Vector3.up * nuc.parentObj.label.text.preferredWidth * nuc.parentObj.label.GetComponent<RectTransform>().localScale.x);

                                nuc.StartCoroutine(nuc.SetState(2, 0));
                            }
                            StartCoroutine(ExpandArrow());
                        }

                        // draw arrow and 
                        rightLine.gameObject.SetActive(true);
                        ReconcileAndDraw(controlTrans, handlePt);
                        //Draw(controlTrans, handlePt);

                        outCount = 0;
                        newHit = true;
                        break;
                    }
                }
            }

            if (!newHit) {
                // detect if no hits for five frames;
                outCount++;
                if (outCount > 5) {
                    outCount = 0;
                    rightLine.gameObject.SetActive(false);
                    if (primeEnv.hovTarget) {
                        // ray has passed out of hov Target -> de-highlight;                            
                        int resetState = 1;
                        if (primeEnv.hovTarget.parentFDGC.inactive)
                            resetState = 3;
                        primeEnv.hovTarget.parentFDGC.Highlight(resetState);
                        primeEnv.hovTarget = null;
                    }

                    if (hovTarget) {
                        if (hovTarget.tag == "NUCLEUS") {
                            // dehighlight;
                            Nucleus nuc = hovTarget.GetComponent<Nucleus>();
                            nuc.StartCoroutine(nuc.SetState(1, 0));
                        }

                        hovTarget = null;
                        arrow.gameObject.SetActive(false);
                    }
                }
            }
        }


    }

    void ReconcileAndDraw(Transform controllerTrans, Vector3 handlePt) {
        // set state of right line and take action depending on state;
        IOGC hovIO = null;
        ObjectGC hovObj = null;
        if (hovTarget)
            if (hovTarget.GetComponent<IOGC>())
                hovIO = hovTarget.GetComponent<IOGC>(); // hov target is function or SysIO;
            else if (hovTarget.tag == "NUCLEUS")
                hovObj = hovTarget.GetComponent<Nucleus>().parentObj; // hov target is nucleus of object;

        if (rightLine.state != rightState) {
            // state has changed -> redraw line and take action;            
            rightLine.SetState(rightState, 0);

            if (rightLine.state == 1) {
                // object has been released -> complete animation;
                if (hovIO) {
                    if (hovIO.parentFDGC.name == "main") {
                        /*
                            // determine current progress of input slide of PSC;
                            float totalD = Vector3.Distance(hovIO.sysIOPSC.pgc.closedPosition, hovIO.sysIOPSC.pgc.openPosition);
                            float curLerp = hovIO.sysIOPSC.pgc.sysIO.transform.localPosition.y / totalD; // exploding;
                            if (!hovIO.sysIOPSC.pgc.exp)
                                curLerp = (totalD - hovIO.sysIOPSC.pgc.sysIO.transform.localPosition.y) / totalD; // collapsing;

                            // complete PSC Explode animation;                      
                            if (curLerp < .1f || (!MovingForward(hovIO.sysIOPSC.pgc.exp) && curLerp < .9f)) {
                                // revert to start state;
                                currentAnim = new Animation();
                                hovIO.sysIOPSC.pgc.Explode(!hovIO.sysIOPSC.pgc.exp, currentAnim);
                                curLerp = hovIO.sysIOPSC.pgc.sysIO.transform.localPosition.y / totalD; // exploding;
                                if (!hovIO.sysIOPSC.pgc.exp)
                                    curLerp = (totalD - hovIO.sysIOPSC.pgc.sysIO.transform.localPosition.y) / totalD; // collapsing;                          
                            }
                            StartCoroutine(currentAnim.Animate(System.Convert.ToInt32(curLerp * (float)Settings.countDown), Settings.countDown));
                            */
                    }
                    else {
                        // complete FC explode;

                    }
                }
                else if (hovObj) {
                    // determine current progress of input slide of Object;
                    float totalD = Vector3.Distance(hovObj.fromPosition, hovObj.toPosition);
                    float curLerp = Vector3.Distance(hovObj.fromPosition, hovObj.transform.localPosition) / totalD;

                    // complete Obj Explode animation;
                    if (curLerp < .1f || (!MovingForward(true) && curLerp < .9f)) {
                        // revert to start state;
                        currentAnim = new Animation();
                        Vector3 saveFrom = hovObj.toPosition;
                        hovObj.Explode(!hovObj.exp, currentAnim);
                        //   hovObj.parentObjGroup.Retract(hovObj, currentAnim);
                        hovObj.fromPosition = saveFrom;
                        curLerp = Vector3.Distance(hovObj.fromPosition, hovObj.transform.localPosition) / totalD;
                    }
                    StartCoroutine(currentAnim.Animate(System.Convert.ToInt32((float)Settings.countDown * curLerp), Settings.countDown));
                }
            }
            else {
                // object is selected -> do initial explode and start new slider animation to drive all sub objects;
                // initial explode and grouping of animation delegates;      
                currentAnim = new Animation();
                if (hovIO) {
                    if (hovIO.parentFDGC.name == "main") {
                        // drop helix / collapse;
                        Animation immediate = new Animation();
                        hovIO.sysIOPSC.pgc.Explode(!hovIO.sysIOPSC.pgc.exp, immediate);
                        StartCoroutine(immediate.Animate(0, 30));

                    }
                    else {
                        // select Function ... change to drag select eventually;
                        hovIO.Select(true);
                        //         currentAnim = new Animation();
                        //         hovIO.parentFDGC.parentObj.parentObjGroup.Retract(hovIO.parentFDGC.parentObj, currentAnim);
                        //         StartCoroutine(currentAnim.Animate(0, Settings.countDown));
                    }
                }
                else if (hovObj) {
                    hovObj.Explode(!hovObj.exp, currentAnim);
                 //   hovObj.Retract(currentAnim);

                }
            }
        }

        // Wand lerp if trigger held;
        if (rightLine.state == 2) {
            if (hovIO) {
                if (hovIO.parentFDGC.name == "main") {
                    // set PSC explode state to wand angle between open and closed / closed and open;
                    if (hovIO.sysIOPSC.pgc.exp)
                        currentAnim.Lerp(WandLerp(controllerTrans, hovIO.sysIOPSC.pgc.closedPosition, hovIO.sysIOPSC.pgc.openPosition));
                    else
                        currentAnim.Lerp(WandLerp(controllerTrans, hovIO.sysIOPSC.pgc.openPosition, hovIO.sysIOPSC.pgc.closedPosition));

                    // track motion of wand to determine forward or reverse motion;
                    movingAve[currPlace] = hovIO.sysIOPSC.pgc.sysIO.transform.localPosition.y;
                    currPlace++;
                    if (currPlace >= 10)
                        currPlace = 0;
                }

            }
            else if (hovObj) {
                // set Obj explode state to wand angle bewteen closed and open;
                //        currentAnim.Lerp(WandLerp(controllerTrans, hovObj.parentObjGroup.transform.TransformPoint(hovObj.fromPosition), hovObj.parentObjGroup.transform.TransformPoint(hovObj.toPosition)));

                // track motion of want to determine forward or reverse motion;
                movingAve[currPlace] = Vector3.Distance(hovObj.fromPosition, hovObj.transform.localPosition);
                currPlace++;
                if (currPlace >= 10)
                    currPlace = 0;
            }
        }

        // draw line;
        Draw(controllerTrans, handlePt);
    }

    void Draw(Transform controllerTrans, Vector3 handlePt) {
        // only draw line for click selection purposes;
        rightLine.DrawLine(rightLine.BezierCurve(new Vector3[3] { Vector3.zero, rightLine.transform.InverseTransformPoint(handlePt), rightLine.transform.InverseTransformPoint(hit.transform.position) }), .2f * Settings.globalScale, false, 2);
    }

    void RayCone(Transform passController) {
        // spiral of rays to detect colliders;
        float alpha = 0f;
        float rad = 0f;
        Vector3 spiralVector;
        for (int ii = 0; ii < rayCone.Length; ii++) {
            spiralVector = new Vector3(rad * Mathf.Cos(alpha), rad * Mathf.Sin(alpha), 1f);

            rayCone[ii] = new Ray(passController.position, passController.TransformDirection(spiralVector));

            alpha += .3f;
            rad += .001f;

        }

    }

    IEnumerator ExpandArrow() {
        Polygon seg;
        float sep = 5f * Settings.globalScale;

        for (int jj = 0; jj < 4; jj++) {
            seg = arrQ[jj];
            seg.transform.localPosition = Vector3.zero;
        }

        // animate;
        for (int ii = Settings.countDown; ii > 1; ii--) {
            for (int jj = 0; jj < 4; jj++) {
                seg = arrQ[jj];
                seg.transform.localPosition = Vector3.Lerp(seg.transform.localPosition, new Vector3(0f, ((float)jj + .5f) * sep, 0f), 1f / (float)ii);
            }
            yield return null;
        }

    }

    // REFERENCE;
    float WandLerp(Transform controlTrans, Vector3 origPos, Vector3 finalPos) {
        // create plane between wand, start and end pts -> measure projected angle of wand;
        Plane plane = new Plane(controlTrans.position, origPos, finalPos);
        Vector3 projection = Vector3.ProjectOnPlane(controlTrans.forward * .3f, plane.normal);

        Vector3 AVec = origPos - controlTrans.position;
        Vector3 BVec = finalPos - controlTrans.position;
        Vector3 CVec = BVec - AVec;

        Vector3 cross1 = Vector3.Cross(AVec, projection);
        Vector3 Three = Vector3.Cross(AVec, cross1);

        float direction = Vector3.Dot(CVec, Three) * Vector3.Dot(projection, Three);

        float a1 = Vector3.Angle(projection, AVec);
        float totalA = Vector3.Angle(AVec, BVec);

        if (direction > 0) {
            if (a1 >= totalA)
                return 1f;
            return a1 / totalA;
        }

        return 0;

    }

    public bool MovingForward(bool forward) {
        // is wand motion moving toward or away from end position;
        float forwardSpeed = 0f;

        // put motion data into array with most recent data at 0;
        float[] temp = new float[10];
        int counter = currPlace + 1;
        if (counter >= 10)
            counter = 0;
        for (int ii = 0; ii < 10; ii++) {
            temp[ii] = movingAve[counter];
            counter++;
            if (counter >= 10)
                counter = 0;
        }

        // compare forward or back depending on explode state;
        if (forward)
            for (int ii = 1; ii < 10; ii++)
                forwardSpeed += temp[ii] - temp[ii - 1];

        else
            for (int ii = 1; ii < 10; ii++)
                forwardSpeed += temp[ii - 1] - temp[ii];

        // reset averages;
        movingAve = new float[10] { 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f };
        currPlace = 0;
        if (forwardSpeed >= 0)
            return false;
        return true;

    }

    // Handlers;
    void HandleControllerButtons() {
        // RIGHT HAND;
        if (rightContIdx >= 0 && rightTracker.isValid) {
            var rightInput = SteamVR_Controller.Input(rightContIdx);
            //   bool rightConnected = SteamVR.instance.hmd.IsTrackedDeviceConnected((uint)rightContIdx);

            //right TRIGGER;
            if (rightInput.GetPressDown(trigger)) {
                // down;
                rightState = 2;
            }

            else if (rightInput.GetPressUp(trigger)) {
                // up;
                rightState = 1;
            }

            //right GRIP;
            if (rightInput.GetPressDown(grip)) {
                // down;
                rightState = 2;
            }
            else if (rightInput.GetPressUp(grip)) {
                // up;
                rightState = 1;
            }

            //right TOUCH;
            if (rightInput.GetTouch(touchPress)) {
                // RIGHT Touch;
                if (primeEnv.program.executing) {
                    Vector2 touchPos = rightInput.GetAxis(touchAxis);
                    rPrct = 1f - (Mathf.Atan2(touchPos.y, touchPos.x) + Mathf.PI) / (2f * Mathf.PI) - .25f;
                    if (rPrct < 0)
                        rPrct += 1f;

                    foreach (Breadcrumbs bC in primeEnv.program.ExecutionStack) {
                        // Set future jump point;
                        bC.jumpTickGO.SetActive(true);
                        bC.jumpTickGO.transform.localRotation = Quaternion.AngleAxis(rPrct * 360f, Vector3.up);
                    }
                }
            }
            else if (rightInput.GetTouchUp(touchPress)) {
                if (primeEnv.program.executing)
                    foreach (Breadcrumbs bC in primeEnv.program.ExecutionStack)
                        bC.jumpTickGO.SetActive(false);
            }

            //right touch press
            if (rightInput.GetPressDown(touchPress)) {
                if (primeEnv.program.executing) {
                    primeEnv.program.pgc.ClearInstances(true);
                    foreach (Breadcrumbs bC in primeEnv.program.ExecutionStack) {
                        // Set future jump point;
                        bC.jumpPoint = System.Convert.ToInt32(rPrct * (float)bC.Count);
                        if (bC.jumpPoint > bC.Count - 2)
                            bC.jumpPoint = bC.Count - 2;
                    }

                    /*
                    if (Settings.paused)
                        main.MM.FadeOut(main.MM.FF);
                    else
                        main.MM.FadeOut(main.MM.Pause);
                    Settings.SetPause();
                    */

                }
                else if (hovTarget)
                    if (hovTarget.GetComponent<IOGC>()) {
                        IOGC hovIO = hovTarget.GetComponent<IOGC>();
                        if (hovIO.parentFDGC.name == "main") {
                            primeEnv.program.StartCoroutine(primeEnv.program.Executor());
                            rightLine.gameObject.SetActive(false);
                        }
                    }
            }

            //right red button
            if (rightInput.GetPressDown(redButton)) {
                // toggle code editor;
                if (hovTarget) {
                    if (hovTarget.GetComponent<IOGC>())
                        primeEnv.CE.Open(hovTarget.transform.parent.GetComponent<SemanticController>());
                }
                else if (primeEnv.CE.gameObject.activeInHierarchy)
                    primeEnv.CE.Close();
            }
        }
    }

    /*
     //LEFT HAND;
            if (leftContIdx >= 0 && leftTracker.isValid) {
                var leftInput = SteamVR_Controller.Input(leftContIdx);

                // left TRIGGER;
                if (leftInput.GetPressDown(trigger)) {
                    // down;

                }
                else if (leftInput.GetPress(trigger)) {
                    // hold;

                }
                else if (leftInput.GetPressUp(trigger)) {
                    // up;


                }

                //left GRIP
                if (leftInput.GetPressDown(grip)) {
                    // down;

                }
                else if (leftInput.GetPressUp(grip)) {
                    // up;


                }

                //left TOUCH;
                if (leftInput.GetTouchDown(touchPress)) {
                    // touching down;
                    leftPreviousTouch = leftInput.GetAxis(touchAxis);
                    leftXTouchDist = 0;
                    leftYTouchDist = 0;
                }
                else if (leftInput.GetTouch(touchPress)) {
                    // SWIPE;
                    Vector2 touchPos = leftInput.GetAxis(touchAxis);
                    Vector2 dist = touchPos - leftPreviousTouch;
                    if (Mathf.Abs(dist.x) > Mathf.Abs(dist.y) * 2) {
                        leftXTouchDist += dist.x;
                        if (leftXTouchDist < -LEFTXTRIGGERDIST) {
                            // swiping left;
                            leftXTouchDist += LEFTXTRIGGERDIST;
                            leftInput.TriggerHapticPulse();
                        }
                        else if (leftXTouchDist > LEFTXTRIGGERDIST) {
                            // swiping right;
                            leftXTouchDist -= LEFTXTRIGGERDIST;
                            leftInput.TriggerHapticPulse();
                        }
                    }
                    else if (Mathf.Abs(dist.y) > Mathf.Abs(dist.x) * 2) {
                        // swiping up;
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
            */

    // Update;
    void Update() {
        //handle inputs
        if (useVive) {
            if (Input.GetKeyDown(KeyCode.Escape)) {
                Destroy(primeEnv.program.gameObject);
                primeEnv.program = null;
                primeEnv.LoadProgram("Program_RSA.txt");
            }


            if (Input.GetKeyDown(KeyCode.BackQuote))
                primeEnv.MM.ScrollTheme(true);

            if (rightTracker.isValid && !primeEnv.program.executing)
                RaycastAndDraw();

            HandleControllerButtons();

            if (primeEnv.CE.gameObject.activeInHierarchy) {
                // snap CE to right controller position;
                primeEnv.CE.transform.position = rightController.transform.position;
                primeEnv.CE.transform.rotation = rightController.transform.rotation;

                primeEnv.CE.transform.Translate(Vector3.up * 20f * Settings.globalScale);
                primeEnv.CE.transform.Translate(Vector3.forward * 20f * Settings.globalScale);
                primeEnv.CE.transform.Rotate(Vector3.right * 30f);
            }

            if (Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Return)) {
                if (!primeEnv.program.pgc.exp) {
                    Animation newAnim = new Animation();
                    primeEnv.program.pgc.Explode(true, newAnim);
                    StartCoroutine(newAnim.Animate(0, Settings.countDown));
                }
                else {
                    //        main.program.pgc.objStack[0].AllExplode(2, null);
                    //       main.program.pgc.objStack[0].AllCollapse(true, null);
                    primeEnv.program.StartCoroutine(primeEnv.program.Executor());
                }

            }

            if (primeEnv.program.ExecutionStack.Count > 0) {
                foreach (Breadcrumbs bc in primeEnv.program.ExecutionStack) {
                    bc.Clock.transform.position = rightController.transform.position;
                    bc.Clock.transform.rotation = rightController.transform.rotation;
                    bc.Clock.transform.Translate(Vector3.forward * -5f * Settings.globalScale);
                }
            }

            // snap pause and FF objects to right controller position;
            primeEnv.MM.Pause.transform.position = rightController.transform.position;
            primeEnv.MM.Pause.transform.rotation = rightController.transform.rotation;
            primeEnv.MM.Pause.transform.Translate(Vector3.up * 2f * Settings.globalScale);
            primeEnv.MM.Pause.transform.Translate(Vector3.forward * -5f * Settings.globalScale);

            primeEnv.MM.FF.transform.position = rightController.transform.position;
            primeEnv.MM.FF.transform.rotation = rightController.transform.rotation;
            primeEnv.MM.FF.transform.Translate(Vector3.up * 2f * Settings.globalScale);
            primeEnv.MM.FF.transform.Translate(Vector3.forward * -5f * Settings.globalScale);
        }

    }

}