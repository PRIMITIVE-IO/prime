using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/* WAYPOINT is reference point for a Link;
 * Waypoint will either be Input/Return (with handles) or Route with invisible point;
 *
 */

public class Waypoint : MonoBehaviour {

    // Persistent Vars;
    // Construction objects;
    GameObject popUp;
    GameObject point;
    Polygon arcL;
    Polygon arcR;
    public TypogenicText labelText;
    Renderer pointRend;

    // external references;
    public Function parentFunct;
    public Link mySendLink; // link to send data to;
    public Link myReceiveLink; // link to recieve data from;    
    public Vector passenger; // current Data/Array that WP contains;
    public List<Link> refLinks = new List<Link>(); // linkCs that are depending on this;
    public Function childFunct;

    // external routing references;
    public OBJ myObj; // if conduit -> reference OBJ;
    public Waypoint pairCond; // if conduit -> pair conduit;
    public Membrane parentMem; // if conduit/escape/perim -> parent mem;
    public Function myFunct; // if escape -> function that is;
    public int perimInd = -1; // position of conduit/escape in mem perimeter || position of perimWP;
    public Waypoint pairMemWP;
    public OBJ centObj;
    public bool bendFor;
    public bool escUp = true;

    public string wayName;   // placeholder for name while initializing;

    // State Vars;
    int state = 1;
    int phase = 0; // 0 - recieving / 1 - holding;
    public string type;   // input / routing / returning;
    int nameOrient; // 0 - internal / 1 - external;
    public bool hasHandles = false;
    bool pointShown = true;
    bool handShown = true;
    bool labelShown = true;
    public bool updMyRoute = false;
    public bool bundleRoutes = false;

    // Animation vars;
    public Vector3 homePos;

    // Calibration Vars;
    public float smallR = Settings.tritD / 2f + 1f;
    float r = Settings.tritD / 2f + 1f;
    public float bigR = Settings.tritD + 1f;
    float LW = 1f;
    Color[] colorList = new Color[3] { Settings.noColor, Settings.offColor2, Settings.onColor };
    Vector2[] angArr = new Vector2[3] { new Vector2(90f, 180f), new Vector2(-45f - 90f, 45f), new Vector2(0f, -90f) };
    float[] orientations = new float[2] { 90f + 45f, 90f }; // label orientations;
    TTextAlignment[] alignments = new TTextAlignment[2] { TTextAlignment.Left, TTextAlignment.Right };

    // INIT Functions;
    void Awake() {
        point = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        point.name = "Point";
        pointRend = point.GetComponent<Renderer>();
        pointRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        point.transform.localScale = new Vector3(1.2f, .1f, 1.2f);
        pointRend.material = Settings.mainMat;
        pointRend.material.color = Settings.offColor2;
        point.transform.parent = transform;
        point.SetActive(false);

        popUp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        popUp.transform.parent = transform;
        popUp.transform.localPosition = Vector3.zero;
        popUp.transform.localScale = new Vector3(4f, 0.1f, 4f);
        TypogenicText lt;
        lt = Items.NewText("", 1, 0, 20f, TTextAlignment.Center, false);
        lt.transform.parent.parent = popUp.transform;
        lt.transform.localPosition = new Vector3(0, 0.1f, 0);
        lt.transform.Rotate(0, 0, 0);
        popUp.transform.localScale = new Vector3(1f, 0.1f, 1f);
        popUp.transform.Rotate(0, 0, 0);
        popUp.SetActive(false);
    }

    IEnumerator Rise(int passCD) {
        // animate;		
        Vector3 bScale = new Vector3(100f, 0.1f, 100f);
        Vector3 sScale = popUp.transform.localScale;
        for (int ii = passCD; ii > 0; ii--) {
            popUp.transform.rotation = Quaternion.Euler(0, 0, 0);
            popUp.transform.localScale = Vector3.Lerp(sScale, bScale, (float)(passCD - ii) / passCD);
            yield return new WaitForFixedUpdate();
        }
        popUp.SetActive(false);
    }

    public void StartPopUp(string text) {
        popUp.SetActive(true);
        popUp.transform.GetChild(0).GetChild(0).GetComponent<TypogenicText>().Text = text;
        StartCoroutine(Rise(System.Convert.ToInt32(Settings.countDown * 3.5f)));
    }

    public void DrawHandles() {
        hasHandles = true;
        point.SetActive(true);

        arcR = Items.NewPoly();
        arcR.DrawRing(r + LW, r, .25f);
        arcR.transform.parent = transform;
        arcR.transform.localPosition = Vector3.zero;

        arcL = Items.NewPoly();
        arcL.DrawRing(r + LW, r, .25f);
        arcL.transform.parent = transform;
        arcL.transform.localPosition = Vector3.zero;
    }

    public void DrawName(string passName) {
        // - prepares name text to be added later (prevent crash);
        wayName = passName;
        labelText = Items.NewText(passName, 1, 0, 20f, TTextAlignment.Left, false);
    }

    public void AddName() {
        // - adds names after initialization to prevent crash;
        if (labelText) {
            labelText.transform.parent.parent = transform;
            labelText.transform.parent.localPosition = new Vector3(0f, 1f, 0f);
            labelText.transform.parent.localEulerAngles = Vector3.zero;
            labelText.gameObject.SetActive(labelShown);
            OrientName(nameOrient);
        }
    }

    // ACTION Functions;
    public void SetName(string passName) {
        // (re)name WP and apply name to other end of link;
        wayName = passName;
        labelText.Text = wayName;
        if (mySendLink) {
            mySendLink.waypoints[mySendLink.waypoints.Count - 1].labelText.Text = wayName; // apply name at far end of send;
        }
        if (myReceiveLink) {
            myReceiveLink.waypoints[0].labelText.Text = wayName; // apply name at far end of recieve;
        }
    }

    public void ReceiveData(Vector dataCont, int passCD) {
        // add pass var and animate handles to "catch";
        passenger = dataCont;
        dataCont.transform.parent = transform;
        dataCont.parentWay = this;
        dataCont.transform.localPosition = Vector3.zero;
        dataCont.transform.localRotation = Quaternion.Euler(Vector3.zero);

        if (parentFunct) {
            // add var to var list and check if full vars;
            parentFunct.varList.Add(dataCont);

            if (parentFunct.name == "SYSIO") {
                Debug.Log(dataCont.labelText.Text.ToString());
            }
            if (parentFunct.name == "COMP" && parentFunct.inputWPs[0].passenger && parentFunct.inputWPs[1].passenger && !parentFunct.Hold && (this == parentFunct.inputWPs[0] || this == parentFunct.inputWPs[1])) {
                parentFunct.inputWPs[0].passenger.Toggle(true, Settings.countDown);
                parentFunct.inputWPs[1].passenger.Toggle(true, Settings.countDown);
                StartCoroutine(DelaySolveCall(Settings.countDown));
            }
            else if (parentFunct.name != "COMP" && parentFunct.varList.Count == parentFunct.totalInp && !parentFunct.Hold) {
                if (parentFunct.name != "IO" && parentFunct.name != "CALL") {
                    foreach (Vector vec in parentFunct.varList) {
                        vec.Toggle(true, Settings.countDown);
                    }
                    StartCoroutine(DelaySolveCall(Settings.countDown));
                }
                else {
                    parentFunct.Solve(); // Solve immediately for IO;
                }
            }
            else {
                dataCont.Toggle(false, Settings.countDown); // Hide;
            }
        }


        // start animations to "catch";
        StartCoroutine(SetState(2, passCD));
        StartCoroutine(SetPhase(1, passCD));
        StartCoroutine(SetSize(smallR, passCD));

        //pop a circle up that displays what was just received.		
        //StartPopUp(dataCont.labelText.Text.ToString());
    }

    IEnumerator DelaySolveCall(int passCD) {
        parentFunct.StartCoroutine(parentFunct.SetState(2, 0));

        for (int ii = passCD; ii > 0; ii--) {
            yield return new WaitForFixedUpdate();
        }

        //on complete;
        parentFunct.Solve();
    }

    public void MoveTo(Vector3 moveTo) {
        // Special move function so that every time WP is moved the corresponding routes and links are updated;
        transform.localPosition = moveTo;
        for (int ii = 0; ii< refLinks.Count; ii++) {
            if (refLinks[ii]) {
                refLinks[ii].StartCoroutine(refLinks[ii].UpdateLink());
            }
        }        
    }

    public void MoveToPos(Vector3 moveTo) {
        // Special move function so that every time WP is moved the corresponding routes and links are updated;
        transform.position = moveTo;
        for (int ii = 0; ii < refLinks.Count; ii++) {
            if (refLinks[ii]) {
                refLinks[ii].StartCoroutine(refLinks[ii].UpdateLink());
            }
        }
    }

    public void Show(bool pointShow, bool handShow, bool labelShow) {
        // show/hide point;
        pointShown = pointShow;
        point.gameObject.SetActive(pointShown);

        // show/hide handles;
        handShown = handShow;
        arcL.gameObject.SetActive(handShown);
        arcR.gameObject.SetActive(handShown);

        // show/hide label;
        labelShown = labelShow;
        if (labelText) {
            labelText.gameObject.SetActive(labelShown);
        }
    }

    public void SetToReceive(int passCD) {
        if (gameObject.activeInHierarchy) {
            // animate handles to "receiving" position;
            StartCoroutine(SetState(1, passCD));
            StartCoroutine(SetSize(smallR, passCD));
            StartCoroutine(SetPhase(0, passCD));
        }
    }

    public void OrientName(int orient) {
        // left or right align for label text;
        nameOrient = orient;
        float pad = r + 1f; // pad is current WP radius + 1f;
        if (labelText) {
            labelText.transform.parent.localEulerAngles = new Vector3(0f, orientations[orient], 0f);
            labelText.Alignment = alignments[orient];
            if (orient == 0) {
                // left align / 45 deg;
                labelText.Alignment = TTextAlignment.Left;
                labelText.transform.localPosition = new Vector3(pad, 0f, labelText.transform.localPosition.z);
            }
            else {
                // right align / straight;
                labelText.Alignment = TTextAlignment.Right;
                labelText.transform.localPosition = new Vector3(-pad, 0f, labelText.transform.localPosition.z);
            }
        }
    }

    public void AutoDestroy() {
        StopAllCoroutines();
        if (parentMem) {
            if (parentMem.escWPs.Contains(this)) {
                parentMem.escWPs.Remove(this);
            }
        }
        Destroy(gameObject);
    }

    public void Release(int passCD) {
        // animate handles to "release" vector;
        StartCoroutine(SetState(0, passCD));
        StartCoroutine(SetSize(smallR, passCD));
        if (mySendLink) {
            // point handles towards link;
            if (mySendLink.waypoints[1].transform.position.z < transform.position.z) {
                StartCoroutine(SetPhase(2, passCD));
            }
            else {
                StartCoroutine(SetPhase(0, passCD));
            }
        }
        else {
            StartCoroutine(SetPhase(0, passCD));
        }
    }

    public void Explode(bool passExp, int passCD) {
        // explode / collapse handles to big / small radius;
        if (passExp) {
            if (passenger.tag == "DATA") {
                StartCoroutine(SetSize(bigR, passCD));
            }
        }
        else {
            StartCoroutine(SetSize(smallR, passCD));
        }
    }

    public void Spread(Vector3 lPos, Vector3 rPos) {
        // spread handles to encompass expanded Array;
        arcL.transform.position = lPos;
        arcL.transform.Translate(Vector3.forward * 3f);
        arcR.transform.position = rPos;
        arcR.transform.Translate(Vector3.forward * 3f);
    }

    // ANIMATION Functions;
    IEnumerator SetSize(float passSize, int passCD) {
        r = passSize;

        // animate;
        for (int ii = passCD; ii > 0; ii--) {
            Sizer((float)(passCD - ii) / passCD);
            yield return new WaitForFixedUpdate();
        }

        // on complete;
        Sizer(1f);
    }

    void Sizer(float lerp) {
        float pad = r + 1f;

        // redraw handles;
        arcL.DrawRing(r + LW, r, .25f);
        arcR.DrawRing(r + LW, r, .25f);

        if (labelText) {
            // position label at exterior of handles;
            labelText.transform.localPosition = Vector3.Lerp(labelText.transform.localPosition, new Vector3(Mathf.Sign(labelText.transform.localPosition.x) * pad, 0f, labelText.transform.localPosition.z), lerp);
        }
    }

    public IEnumerator SetState(int passState, int passCD) {
        state = passState;
        pointRend.material.color = colorList[passState];
        if (labelText) {
            labelText.SetState(passState);
        }

        if (hasHandles) {
            Color tempColor = colorList[state];


            arcL.gameObject.SetActive(handShown);
            arcR.gameObject.SetActive(handShown);

            // animate;
            for (int ii = passCD; ii > 0; ii--) {
                Stater(arcL.rend, arcR.rend, tempColor, 1f / ii);
                yield return new WaitForFixedUpdate();
            }

            // on complete;
            Stater(arcL.rend, arcR.rend, tempColor, 1f);
            if (state == 0) {
                arcL.gameObject.SetActive(false);
                arcR.gameObject.SetActive(false);
            }
        }
    }

    void Stater(Renderer rendL, Renderer rendR, Color tempColor, float lerp) {
        rendL.material.color = Color.Lerp(rendL.material.color, tempColor, lerp);
        rendR.material.color = Color.Lerp(rendR.material.color, tempColor, lerp);
    }

    IEnumerator SetPhase(int passPhase, int passCD) {
        phase = passPhase;

        // animate;
        for (int ii = passCD; ii > 1; ii--) {
            Phaser(1f / ii);
            yield return new WaitForFixedUpdate();
        }

        // on complete;
        Phaser(1f);
    }

    void Phaser(float lerp) {
        float ang = 0f;
        if (myReceiveLink) {
            // rewrite ..point towards link;
            if (myReceiveLink.waypoints.Count > 1) {
                ang = transform.rotation.eulerAngles.y - myReceiveLink.waypoints[myReceiveLink.waypoints.Count - 2].transform.rotation.eulerAngles.y;
            }
        }
        arcL.transform.localEulerAngles = new Vector3(0f, Mathf.LerpAngle(arcL.transform.localEulerAngles.y, angArr[phase].x - ang, lerp), 0f);
        arcR.transform.localEulerAngles = new Vector3(0f, Mathf.LerpAngle(arcR.transform.localEulerAngles.y, angArr[phase].y - ang, lerp), 0f);

    }

    // UPDATE;
    public void UpdateWPOrientation() {
        SetPhase(phase, 0);
    }
}
