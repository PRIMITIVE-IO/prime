using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class IOFunct : Function {

    // Persistent Objects;
    GameObject ioFlipL;
    GameObject ioFlipR;
    public FunctCont parentFunctCont;
    public List<Link> InpLinks = new List<Link>();  // links feeding into function;
    public List<CallFunct> CallerList = new List<CallFunct>(); // list of call functions referencing this;
    public int closestPerimWPInd;

    // State Vars;
    bool open = true;
    bool expa = false;

    // Calibration Vars;
    float expaSep = 3f;
    float compSep = 2f;
    float inR = Settings.varD1 / 3f;
    float retPad = 5f;
    Vector3[] rotAngs = new Vector3[2] { new Vector3(60, -60, -120), new Vector3(120, -120, -120) };

    // INIT Functions;
    void Awake() {
        // drop route WP;
        AddWaypoint(Items.NewWaypoint(true, "I"), new Vector3(0f, 0f, -inR-5f), "I");
        totalInp = 0;

        // return WP (larger label);
        AddWaypoint(Items.NewWaypoint(true, "U"), new Vector3(0f, 0f, inR + 3f), "U");
        returnWP.labelText.Size = 40f * Settings.mainSizeMult;
        returnWP.labelText.transform.localPosition = new Vector3(returnWP.labelText.transform.localPosition.x, 0f, 40f * .05f);
        returnWP.Show(true, true, true);

        Link retLink = Items.NewLink(baseF);
        retLink.LinkAB(this, inputWPs[0], this, returnWP);
        retLink.Show(false);
    }

    void Start() {
        // rename label and all inputs after parent functC has been init;
        returnWP.labelText.Text = parentFunctCont.name;
        int count = 0;
        foreach (Waypoint wp in inputWPs) {
            if (count > 0) {
                wp.SetName("VAR" + inputWPs.IndexOf(wp).ToString());
            }
            count++;
        }

        StartCoroutine(DelayAction());
    }

    IEnumerator DelayAction() {
        yield return new WaitForEndOfFrame();

        // init fC data after setup;
        if (baseF) {
            StartCoroutine(ExpandInps(false, 0));
        }
        GetBoundingBox();
        parentFunctCont.GetFCH();
    }

    public override void DrawBase() {
        // draw circ and ring ();
        // circ;
        Polygon circ = Items.NewPoly();
        circ.DrawCirc(inR, 1f);
        circ.transform.parent = transform;
        backModels.Add(circ.rend);

        // ring;
        Polygon ring = Items.NewPoly();
        if (baseF) {
            ring.DrawRing(inR + LW, inR, 1f);
        }
        else {
            Vector3[] ptCirc = new Vector3[36];
            for (int ii = 0; ii < 36; ii++) {
                ptCirc[ii] = new Vector3(inR * Mathf.Sin(2f * ii * Mathf.PI / 36), 0f, inR * Mathf.Cos(2f * ii * Mathf.PI / 36));
            }
            ring.DrawTube(ptCirc, LW * .5f, true);
        }
        ring.transform.parent = transform;
        outlineModels.Add(ring.rend);
    }

    public override void DrawMachinery() {
        // draw flippers and place in containers;
        ioFlipL = new GameObject();
        ioFlipL.name = "IOFlipL";
        ioFlipL.transform.parent = transform;
        NewHalf(ioFlipL);
        ioFlipL.transform.Translate(Vector3.up * .5f);

        ioFlipR = new GameObject();
        ioFlipR.name = "IOFlipR";
        ioFlipR.transform.parent = transform;
        NewHalf(ioFlipR);
        ioFlipR.transform.Translate(Vector3.up * .5f);

        base.DrawMachinery();
    }

    // ACTION Functions;
    public override void Return() {
        base.Return();
        StartCoroutine(Toggle(true, Settings.countDown));

        // remove from parent fC and collapse base if last solve state;
        if (parentFunctCont.parentFC) {
            parentFunctCont.parentFC.FunctStack.Remove(parentFunctCont);
            if (parentFunctCont.parentFC.FunctStack.Count == 0) {
                parentFunctCont.parentFC.StartCoroutine(parentFunctCont.parentFC.Explode(false, true, Settings.countDown));
            }
        }
    }

    public override void Solve() {
        if (open) {
            // send vars into function;
            StartCoroutine(Toggle(false, Settings.countDown));
            SendVars();
            StartCoroutine(SetState(2, 0));
        }
        else {
            // return var to caller;
            Return();
        }
    }

    public override Function Clone(FunctCont cloneFuncCont) {
        return null; // blank override;
    }

    public override void Select(bool select) {
        base.Select(select);
        int newState = 1;
        if (select) {
            // explode if collapsed / collapse if exploded;
            newState = 2;
            parentFunctCont.StartCoroutine(parentFunctCont.Explode(!parentFunctCont.exp, true, Settings.countDown));
        }

        if (baseF) {
            // (De)activate and blink IO's return link;
            if (returnWP.myReceiveLink) {
                StartCoroutine(returnWP.myReceiveLink.SetState(newState, Settings.countDown));
            }
            returnWP.labelText.enabled = select;
            if (select) {
                StartCoroutine(returnWP.myReceiveLink.Blink(Settings.countDown));
            }
        }
    }

    public IEnumerator ExpandInps(bool passEx, int passCD) {
        expa = passEx;

        // animate;
        for (int ii = passCD; ii > 1; ii--) {
            Expander(1f / ii);
            yield return new WaitForFixedUpdate();
        }

        // on complete;
        Expander(1f);
    }

    public void SendInput(Function target, Waypoint passWay) {
        // create new inpWP and link and attach to function WP that is requesting;
        Waypoint newInpWP = Items.NewWaypoint(true, "I");
        AddWaypoint(newInpWP, Vector3.zero, "I");
        newInpWP.OrientName(1);
        newInpWP.transform.localEulerAngles = new Vector3(0f, -60f, 0f);
        newInpWP.SetToReceive(0);

        Link link = Items.NewLink(baseF);
        link.transform.parent = transform;
        //link.gameObject.SetActive(!baseF);
        InpLinks.Add(link); // add link to main list;

        // link between new inpWP and requesting wp;
        link.LinkAB(this, newInpWP, target, passWay);

        // thread link up through each parent function;
        link.Thread(target);
    }

    public IEnumerator Toggle(bool passOpen, int passCD) {
        // flip open/close io flippers;
        open = passOpen;

        // animate;
        for (int ii = passCD; ii > 1; ii--) {
            Toggler(1f / ii);
            yield return new WaitForFixedUpdate();
        }

        // on complete;
        Toggler(1f);
        if (!open) {
            StartCoroutine(Cycle());
        }

    }

    void SendVars() {
        // send all vars into funct;
        int count = 0;
        foreach (Vector vec in varList) {
            if (expa) {
                InpLinks[count].StartCoroutine(InpLinks[count].SendAB(vec, Settings.countDown * 3)); // animate vector drop;
            }
            else {
                InpLinks[count].waypoints[InpLinks[count].waypoints.Count - 1].ReceiveData(vec, 0); // drop vectors immediately;
            }
            count++;
        }

        if (expa) {
            StartCoroutine(Discharge(40));
        }
        else {
            // instantly solve each sub Function;
            foreach (Function subF in parentFunctCont.SubFunctList) {
                if (subF.totalInp == subF.varList.Count) {
                    subF.Solve();
                }
            }
        }

        // setup IO for return route;
        varList.Clear();
        totalInp = 1;
    }

    // ANIMATION Functions;
    void Expander(float lerp) {
        float mySep = compSep;
        if (expa) {
            mySep = expaSep;
        }

        // expand input waypoints in long line or collapse in short line;
        Vector3 prevWP = new Vector3(0, 0f, inR * .5f + retPad);
        int count = 0;
        foreach (Waypoint wp in inputWPs) {
            if (count > 0) {
                wp.MoveTo(Vector3.Lerp(wp.transform.localPosition, new Vector3(0f, prevWP.y, prevWP.z + mySep), lerp));
                wp.transform.localRotation = Quaternion.Lerp(wp.transform.localRotation, Quaternion.Euler(0f, -60f, 0f), lerp);
                prevWP = wp.transform.localPosition;
                wp.mySendLink.StartCoroutine(wp.mySendLink.UpdateLink());
            }
            count++;
        }

        // move return wp to top of inp wp stack;
        if (inputWPs.Count > 1) {
            Vector3 toPos = inputWPs[inputWPs.Count - 1].transform.localPosition;
            returnWP.MoveTo(Vector3.Lerp(returnWP.transform.localPosition, new Vector3(toPos.x, toPos.y, toPos.z + 5f), lerp));
            returnWP.myReceiveLink.StartCoroutine(returnWP.myReceiveLink.UpdateLink());
        }

    }

    protected override void Exploder(float lerp) {
        // blank overwrite;
    }

    void Toggler(float tlerp) {
        int ind = 0;
        if (!open) {
            ind = 1;
        }
        ioFlipL.transform.localEulerAngles = new Vector3(0f, Mathf.LerpAngle(ioFlipL.transform.localEulerAngles.y, rotAngs[ind].x, tlerp), 0f);
        ioFlipR.transform.localEulerAngles = new Vector3(0f, Mathf.LerpAngle(ioFlipR.transform.localEulerAngles.y, rotAngs[ind].y, tlerp), 0f);
    }

    // REFERENCE Functions;
    void NewHalf(GameObject addTo) {
        // create flip back and outline <_>;
        float side1 = inR * .45f;
        float side2 = side1 * .5f;

        float x1 = Mathf.Sqrt(3f) * side1;
        float x2 = x1 - side2 / 2f;
        float y1 = -side1;
        float y2 = y1 - side2 * Mathf.Sqrt(3f) * .5f;

        Vector3[] skinList = new Vector3[5];
        skinList[0] = Vector3.zero;
        skinList[1] = new Vector3(x1, 0f, y1);
        skinList[2] = new Vector3(x2, 0f, y2);
        skinList[3] = new Vector3(-x2, 0f, y2);
        skinList[4] = new Vector3(-x1, 0f, y1);

        int[] indList = new int[9] { 0, 1, 2, 0, 2, 3, 0, 3, 4 };

        Polygon flatBase = Items.NewPoly();
        flatBase.Draw3DPoly(skinList, indList);
        flatBase.transform.parent = addTo.transform;
        machineModels.Add(flatBase.rend);

        flatBase.transform.Translate(Vector3.back * .5f);
    }
}
