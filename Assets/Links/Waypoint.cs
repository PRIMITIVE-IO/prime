using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/* WAYPOINT is reference point for a LinkContainer;
 * Waypoint will either be Input/Return (with handles) or Route with invisible point;
 *
 */

public class Waypoint : MonoBehaviour {

    // Persistent Vars;
    // Construction objects;
    GameObject point;
    Polygon arcL;
    Polygon arcR;
    public TypogenicText labelText;
    Renderer pointRend;

    // external references;
    public Monad parent;
    public bool parFunct = false;
    public List<LinkContainer> mySendLinks = new List<LinkContainer>(); // link to send data to;
    public LinkContainer myReceiveLink; // link to recieve data from;    
    public Vector passenger; // current Data/Array that WP contains;
    public List<LinkContainer> refLinks = new List<LinkContainer>(); // linkCs that are depending on this;
    public Monad childFunct;
    public List<LinkContainer[]> refRoutes = new List<LinkContainer[]>();

    // external routing references;
    public OBJ myObj; // if conduit -> reference OBJ;
    public Waypoint pairCond; // if conduit -> pair conduit;
    public Membrane parentMem; // if conduit/escape -> parent mem;
    public CallFunct myCall; // if escape -> function that is;
    public OBJ centObj;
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

    }

    public void DrawHandles() {
        hasHandles = true;
        point.SetActive(true);

        arcR = Items.NewPoly(false);
        arcR.DrawRing(r + LW, r, .25f);
        arcR.transform.parent = transform;
        arcR.transform.localPosition = Vector3.zero;

        arcL = Items.NewPoly(false);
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
        if (mySendLinks.Count > 0) {
            foreach (LinkContainer sendL in mySendLinks) {
                sendL.endWP.name = wayName;
                sendL.endWP.labelText.Text = wayName; // apply name at far end of send;
            }
        }
        if (myReceiveLink) {
            myReceiveLink.startWP.name = wayName;
            myReceiveLink.startWP.labelText.Text = wayName; // apply name at far end of recieve;
        }
    }

    public void ReceiveVec(Vector passVec, int passCD) {
        // add pass var and animate handles to "catch";
        passenger = passVec;
        passVec.transform.parent = transform;
        passVec.parentWay = this;
        passVec.transform.localPosition = Vector3.zero;
        passVec.transform.localRotation = Quaternion.Euler(Vector3.zero);

        if (parent) {
            if (parent.GetComponent<Function>()) {
                Function parentFunct = parent.GetComponent<Function>();
                // add var to var list and check if full vars -> this will trigger Funct Solve();
                parentFunct.varList.Add(passVec);
                if (!parentFunct.baseF) {
                    if (!parentFunct.CheckSolve()) {
                        if (parentFunct.multStack && parentFunct.GetComponent<MultFunct>()) {

                        }
                        else {
                            passVec.Toggle(false, Settings.countDown); // hide vector;
                        }
                    }
                }
                else {
                    passVec.Toggle(false, Settings.countDown); // hide vector;
                }

                if (parentFunct.name == "SYSIO") {
                    Debug.Log(passVec.labelText.Text.ToString()); // display result on console;
                }

            }
        }

        // start animations to "catch";
        if (gameObject.activeInHierarchy) {
            StartCoroutine(SetState(2, passCD));
            StartCoroutine(SetPhase(1, passCD));
            StartCoroutine(SetSize(smallR, passCD));
        }


    }

    public void SendVec(int passCD) {
        Vector[] cloneVec = new Vector[mySendLinks.Count];
        cloneVec[0] = passenger;
        for (int ii = 1; ii < cloneVec.Length; ii++) {
            cloneVec[ii] = passenger.Clone();
        }

        List<LinkContainer> tempSendLinks = new List<LinkContainer>();
        tempSendLinks.AddRange(mySendLinks);
        int count = 0;
        foreach (LinkContainer sendL in tempSendLinks) {
            sendL.StartCoroutine(sendL.SendAB(cloneVec[count], passCD)); // animate drop;
            count++;
        }

    }

    public Vector SendNewVec(int passCD) {
        Vector[] cloneVec = new Vector[mySendLinks.Count];
        cloneVec[0] = Items.NewData(0);
        for (int ii = 1; ii < cloneVec.Length; ii++) {
            cloneVec[ii] = cloneVec[0].Clone();
        }

        List<LinkContainer> tempSendLinks = new List<LinkContainer>();
        tempSendLinks.AddRange(mySendLinks);
        int count = 0;
        foreach (LinkContainer sendL in tempSendLinks) {
            sendL.StartCoroutine(sendL.SendAB(cloneVec[count], passCD)); // animate drop;
            count++;
        }

        return cloneVec[0];
    }

    public void MoveTo(Vector3 moveTo) {
        // Special move function so that every time WP is moved the corresponding routes and links are updated;
        transform.localPosition = moveTo;
        UpdateAllLinks();
    }

    public void MoveToPos(Vector3 moveTo) {
        // Special move function so that every time WP is moved the corresponding routes and links are updated;
        transform.position = moveTo;
        UpdateAllLinks();
    }

    public void UpdateAllLinks() {
        //Main m = GameObject.FindGameObjectWithTag("MAIN").GetComponent<Main>();
        //m.LC.UpdateLinks();
        for (int ii = 0; ii < refLinks.Count; ii++) {
            if (refLinks[ii]) {
                if (refLinks[ii].gameObject.activeInHierarchy) {
                    refLinks[ii].StartCoroutine(refLinks[ii].UpdateLink());
                }
            }
        }
        foreach (LinkContainer sendL in mySendLinks) {
            if (sendL.gameObject.activeInHierarchy) {
                sendL.StartCoroutine(sendL.UpdateLink());
            }
        }
        if (myReceiveLink) {
            if (myReceiveLink.gameObject.activeInHierarchy) {
                myReceiveLink.StartCoroutine(myReceiveLink.UpdateLink());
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
        if (mySendLinks.Count > 0) {
            // point handles towards link;
            if (mySendLinks[0].waypoints[1].transform.position.z < transform.position.z) {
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

    public void Select(bool passSelect) {
        if (myReceiveLink) {
            myReceiveLink.Show(passSelect);
            if (passSelect) {
                myReceiveLink.StartCoroutine(myReceiveLink.SetState(2, 0));
                myReceiveLink.StartCoroutine(myReceiveLink.Blink(Settings.countDown));
                // myReceiveLink.StartCoroutine(myReceiveLink.UpdateLink());
            }
            else {
                //   myReceiveLink.StartCoroutine(myReceiveLink.SetState(1, 0));
            }
        }
        foreach (LinkContainer sendL in mySendLinks) {
            sendL.Show(passSelect);
            if (passSelect) {
                sendL.StartCoroutine(sendL.SetState(2, 0));
                sendL.StartCoroutine(sendL.Blink(Settings.countDown));
                //  sendL.StartCoroutine(sendL.UpdateLink());
            }
        }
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

    public int RouteIndPos(LinkContainer passLink) {
        int count = 0;
        foreach (LinkContainer[] route in refRoutes) {
            foreach (LinkContainer link in route) {
                if (link == passLink) {
                    return count;
                }
            }
            count++;
        }
        return 0;
    }

    // UPDATE;
    public void UpdateWPOrientation() {
        SetPhase(phase, 0);
    }
}