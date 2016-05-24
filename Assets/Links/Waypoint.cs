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
    public Polygon point;
    Polygon arcL;
    Polygon arcR;
    public TextBox labelText;

    // external references;
    public Vector passenger; // current Data/Array that WP contains;
    public Monad childFunct;
    public List<Link> refLinks = new List<Link>(); // linkCs that are depending on this;

    public StraightLink myIntObjLink; // Link between two objects;
    public CircleLink myMemLink; // Link on perimeter of membrane;
    public StraightLink myEscLink; // Link escaping Call Funct to membrane;
    public Link myReceiveLink; // link that feeds WP;
    public List<Link> mySendLinks = new List<Link>();

    // external routing references;
    public ObjectGC myObj; // if conduit -> reference ObjectGC;
    public Waypoint pairCond; // if conduit -> pair conduit;
    public Membrane parentMem; // if conduit/escape -> parent mem;
    public Waypoint myEscPair; // if escape -> function that is;
    public IOGC myReceiver;
    public IOGC myParentIO;
    public ObjectGC centObj;
    public bool escUp = true;
    public bool toNuc = false;
    public bool rhs;
    public GameObject myTipGroup;
    public FunctionDeclGC myEscFC;

    // bypass vars;
    public List<Waypoint> parentList;
    public Waypoint myTip;
    public int selfInd;
    public int extInd;
    public int intInd;

    // State Vars;
    int state = 1;
    int phase = 0; // 0 - recieving / 1 - holding;
    int nameOrient = 0; // 0 - internal / 1 - external;
    public bool hasHandles = false;
    bool pointShown = false;
    bool handShown = false;
    bool labelShown = false;

    // Animation vars;
    public Vector3 homePos;
    public float currChord = 0f; // used to lerp escWP to position on mem;

    // Calibration Vars;
    public float smallR = Settings.tritD / 2f + 1f * Settings.globalScale;
    float r = Settings.tritD / 2f + 1f * Settings.globalScale;
    public float bigR = Settings.tritD + 1f * Settings.globalScale;
    float LW = 1f * Settings.globalScale;
    Color[] colorList = new Color[3] { Settings.noColor, Settings.offColor, Settings.onColor };
    Vector2[] angArr = new Vector2[3] { new Vector2(90f, 180f), new Vector2(-45f - 90f, 45f), new Vector2(0f, -90f) };
    Quaternion[] orientations;

    //    TextAnchor[] alignments = new TextAnchor[2] { TextAnchor.MiddleLeft, TextAnchor.MiddleRight };

    // INIT Functions;

    Waypoint() {
        orientations = new Quaternion[2] { Quaternion.AngleAxis(90f + 45f, transform.up), Quaternion.AngleAxis(-90f, transform.up) }; // label orientations;
    }

    public void Build() {
        if (pointShown)
            DrawPoint();
        if (GetComponent<ExprVarSC>() && labelShown) {
            DrawName();
            if (transform.parent.GetComponent<CallGC>() && transform.parent.GetComponent<ExprListGC>().returnWP == this) {
                transform.localRotation = Quaternion.identity;
                labelText.transform.Translate(Vector3.right * 2.5f * Settings.globalScale);
                labelText.transform.Translate(Vector3.down * 5f * Settings.globalScale);
            }

        }
    }

    public void Dstroy() {
        if (point) {
            Destroy(point);
            point = null;
        }
        if (labelText) {
            Destroy(labelText);
            labelText = null;
        }
    }

    public void DrawHandles() {
        hasHandles = true;
        point.gameObject.SetActive(true);

        arcR = Items.NewPoly(false);
        arcR.DrawRing(r + LW, r, .25f, 0f);
        arcR.transform.SetParent(transform, false);
        arcR.transform.localPosition = Vector3.zero;

        arcL = Items.NewPoly(false);
        arcL.DrawRing(r + LW, r, .25f, 0f);
        arcL.transform.SetParent(transform, false);
        arcL.transform.localPosition = Vector3.zero;
    }

    public void DrawName() {
        // - add text to WP;
        labelText = Items.NewText(name, false, 20, TextAnchor.MiddleLeft, true);
        labelText.transform.SetParent(transform, false);
        labelText.gameObject.SetActive(labelShown);
        OrientName(nameOrient);
    }

    public void DrawPoint() {
        GameObject pointGO = Instantiate(Shapes.cylinder.gameObject);
        pointGO.SetActive(true);
        point = pointGO.GetComponent<Polygon>();
        point.name = "Point";
        point.transform.localScale = new Vector3(.8f * Settings.globalScale, .1f * Settings.globalScale, .8f * Settings.globalScale);
        point.rend.material.color = Settings.offColor;
        point.transform.SetParent(transform, false);
    }

    // ACTION Functions;
    public void SetName(string passName) {
        // (re)name WP and apply name to other end of link;
        labelText.Set(passName);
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
        foreach (Link link in refLinks)
            if (link.gameObject.activeInHierarchy)
                link.UpdateLink(false);

    }

    public void Show(bool pointShow, bool handShow, bool labelShow) {
        // show/hide point;
        pointShown = pointShow;
        if (point)
            point.gameObject.SetActive(pointShown);


        // show/hide handles;
        handShown = handShow;
        if (arcL) {
            arcL.gameObject.SetActive(handShown);
            arcR.gameObject.SetActive(handShown);
        }

        // show/hide label;
        labelShown = labelShow;
        if (labelText)
            labelText.gameObject.SetActive(labelShown);

    }

    public void SetToReceive(int passCD) {
        if (gameObject.activeInHierarchy) {
            // animate handles to "receiving" position;
            StartCoroutine(SetState(1, passCD));
            StartCoroutine(SetSize(smallR, passCD));
            StartCoroutine(SetPhase(0, passCD));
        }
    }

    public void Hold(int passCD) {
        // start animations to "catch";
        if (gameObject.activeInHierarchy) {
            StartCoroutine(SetState(2, passCD));
            StartCoroutine(SetPhase(1, passCD));
            StartCoroutine(SetSize(smallR, passCD));
        }
    }

    public void OrientName(int orient) {
        // left or right align for label text;
        nameOrient = orient;
        float pad = r - .5f * Settings.globalScale; // pad is current WP radius + 1f..;
        if (labelText) {
            // either right horiz or 45 ang;
            transform.localRotation = orientations[nameOrient];
            //   labelText.SetAlign(alignments[nameOrient]);
            labelText.transform.localPosition = Vector3.zero;
            labelText.transform.Translate(Vector3.right * pad);
        }
    }

    public void AutoDestroy() {
        StopAllCoroutines();
        if (parentMem)
            if (parentMem.escWPs.Contains(this))
                parentMem.escWPs.Remove(this);

        Destroy(gameObject);
    }

    public void Release(int passCD) {
        // animate handles to "release" vector;
        StartCoroutine(SetState(0, passCD));
        StartCoroutine(SetSize(smallR, passCD));

        StartCoroutine(SetPhase(0, passCD));

    }

    public void Explode(bool passExp, int passCD) {
        // explode / collapse handles to big / small radius;
        if (passExp)
            if (passenger.tag == "DATA")
                StartCoroutine(SetSize(bigR, passCD));
            else
                StartCoroutine(SetSize(smallR, passCD));

    }

    public void Spread(Vector3 lPos, Vector3 rPos) {
        // spread handles to encompass expanded Array;
        arcL.transform.position = lPos;
        arcL.transform.Translate(Vector3.forward * 3f * Settings.globalScale);
        arcR.transform.position = rPos;
        arcR.transform.Translate(Vector3.forward * 3f * Settings.globalScale);
    }

    public void Select(bool passSelect) {

    }

    // ANIMATION Functions;
    IEnumerator SetSize(float passSize, int passCD) {
        r = passSize;

        // animate;
        for (int ii = passCD; ii > 1; ii--) {
            Sizer((float)(passCD - ii) / passCD);
            //yield return new WaitForFixedUpdate();
            yield return null;
        }

        // on complete;
        Sizer(1f);
    }

    void Sizer(float lerp) {
        float pad = r + 1f * Settings.globalScale;

        // redraw handles;
        if (arcL) {
            arcL.DrawRing(r + LW, r, .25f, 0f);
            arcR.DrawRing(r + LW, r, .25f, 0f);
        }

        if (labelText) {
            // position label at exterior of handles;
            labelText.transform.localPosition = Vector3.Lerp(labelText.transform.localPosition, new Vector3(Mathf.Sign(labelText.transform.localPosition.x) * pad, 0f, labelText.transform.localPosition.z), lerp);
        }
    }

    public IEnumerator SetState(int passState, int passCD) {
        state = passState;
        point.rend.material.color = colorList[passState];
        if (labelText)
            //  labelText.SetState(passState);

            if (hasHandles) {
                Color tempColor = colorList[state];

                arcL.gameObject.SetActive(handShown);
                arcR.gameObject.SetActive(handShown);

                // animate;
                for (int ii = passCD; ii > 1; ii--) {
                    Stater(arcL.rend, arcR.rend, tempColor, 1f / ii);
                    //yield return new WaitForFixedUpdate();
                    yield return null;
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
        if (rendL.material.HasProperty("_Color")) {
            rendL.material.color = Color.Lerp(rendL.material.color, tempColor, lerp);
            rendR.material.color = Color.Lerp(rendR.material.color, tempColor, lerp);
        }
    }

    IEnumerator SetPhase(int passPhase, int passCD) {
        phase = passPhase;

        // animate;
        for (int ii = passCD; ii > 1; ii--) {
            Phaser(1f / ii);
            // yield return new WaitForFixedUpdate();
            yield return null;
        }

        // on complete;
        Phaser(1f);
    }

    void Phaser(float lerp) {
        float ang = 0f;

        if (arcL) {
            arcL.transform.localEulerAngles = new Vector3(0f, Mathf.LerpAngle(arcL.transform.localEulerAngles.y, angArr[phase].x - ang, lerp), 0f);
            arcR.transform.localEulerAngles = new Vector3(0f, Mathf.LerpAngle(arcR.transform.localEulerAngles.y, angArr[phase].y - ang, lerp), 0f);
        }
    }

    // UPDATE;
    public void UpdateWPOrientation() {
        SetPhase(phase, 0);
    }
}