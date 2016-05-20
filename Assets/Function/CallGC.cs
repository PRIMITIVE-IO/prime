using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;

public class CallGC : ExprListGC {

    // Persistent Objects;
    // External;
    public IOGC receiverIO; // IO;   
                            // public Text label;

    // Waypoints;
    //public Waypoint escapeWP; // WP at edge of Public membrane;
    public Waypoint intObWP; // WP between this ObjectGC and other ObjectGC at Pub mem radius;

    // Links;
    public StraightLink escLink1;
    public StraightLink escLink2;
    public LinkGroup myEscLG;

    // Internal
    Polygon spinner;
    float spinRot = 0f;
    float spacing = 5f * Settings.globalScale;
    TextBox labelText;

    public bool right = true;

    // calibration vars;
    float varD1 = Settings.varD1 * 2f / 3f;

    public CallGC() {
        backType = 4;
    }

    // INIT Functions;
    public override void Build() {
        if (GetComponent<CallSC>().Children[0].GetComponent<ExprVarSC>().zeroArg) {
            // link var to param in IO thru LG;
            //foreach (Waypoint wp in ioFunct.inputWPs)
            //LinkIOInputToVar(wp, monadList[parent].inputWPs[ind]);
            return;
        }

        shown = true;
        InitContGOs();
        BuildWPsAndLinks();

        CallSC callSC = (CallSC)SC;
        AddInpWPs(callSC.Children.Count - 1);

        DrawBase();
        DrawMachinery();
        StartCoroutine(SetState(1, 0));
    }

    public override void Dstroy() {
        Destroy(baseGO);
        Destroy(wpsAndLinksGO);
        Destroy(CloneParent);

        baseGO = null;
        wpsAndLinksGO = null;
        CloneParent = null;

        inputWPs.Clear();

        returnWP = null;

        myReturnLGs.Clear();
        mySendLGs.Clear();

        outlineModels.Clear();
        backModels.Clear();
        OpList.Clear();
        machineModels.Clear();
        internalLinks.Clear();
        shiftLinks.Clear();

        Clones.Clear();

    }

    protected override void BuildWPsAndLinks() {
        // add ret waypoint;
        AddWaypoint(Items.NewWaypoint(true, "U", false), Vector3.zero, "U"); // point for return Var;
        returnWP.SetToReceive(0);

        // add mid routing wp - 0;
        Waypoint midWP = Items.NewWaypoint(false, "O", false);
        AddWaypoint(midWP, new Vector3(0f, 0f, -varD1 * .5f), "O");
        midWP.transform.Rotate(Vector3.up, 90f);

        // add side routing wp - 1;
        Waypoint sideWP = Items.NewWaypoint(false, "O", false);
        AddWaypoint(sideWP, new Vector3(varD1, 0f, -varD1 * .5f), "O");

        // dummy iWP;
        AddWaypoint(Items.NewWaypoint(true, "I", false), Vector3.zero, "I");
        inputWPs[0].gameObject.SetActive(false);

        StraightLink sL = Items.NewStraightLink(returnWP, routingWPs[0], wpsAndLinksGO.transform);
        internalLinks.Add(sL);
        routingWPs[0].myReceiveLink = sL;

        escLink1 = Items.NewStraightLink(routingWPs[0], routingWPs[1], wpsAndLinksGO.transform);
        escLink2 = Items.NewStraightLink(routingWPs[1], routingWPs[0], wpsAndLinksGO.transform); // second link that is temporarily linked back to [0];

        routingWPs[0].myEscLink = escLink1;
        routingWPs[1].myEscLink = escLink2;
        routingWPs[1].selfInd = 0;
    }

    public override void DrawBase() {
        // draw circle ();
        base.DrawBase();
        backModels[0].transform.Translate(Vector3.back * varD1 * .5f);
        outlineModels[0].transform.Translate(Vector3.back * varD1 * .5f);

    }

    public override void DrawMachinery() {
        // arrow;
        // <;
        spinner = Items.NewPoly(false);

        Vector3[] verts = new Vector3[4];
        verts[0] = new Vector3(0f, 0f, .3f * varD1 * .5f);
        verts[1] = new Vector3(.3f * varD1 * .7f, 0f, 0f);
        verts[2] = new Vector3(0f, 0f, .3f * -varD1 * .5f);
        verts[3] = new Vector3(.3f * -varD1 * .3f, 0f, 0f);

        int[] ind = new int[6] { 0, 1, 3, 2, 3, 1 };

        spinner.Extrude(verts, ind, .7f * Settings.globalScale, false);
        spinner.transform.SetParent(baseGO.transform, false);
        spinner.transform.localPosition = new Vector3(0f, 0f, -varD1 * .5f);

        machineModels.Add(spinner);

        base.DrawMachinery();
        /*
        label = Items.NewText(name, false, 20, TextAnchor.MiddleLeft, true);
        label.transform.SetParent(transform, false);
        label.gameObject.SetActive(false);
        label.transform.localPosition = new Vector3(varD1 * .5f + .5f * Settings.globalScale, 0f, -varD1 * .5f - 1f * Settings.globalScale);
    */
    }

    // ACTION Functions;
    public override void SmartClone() {
        base.SmartClone();
    }

    public override void SmartDestroy() {
        base.SmartDestroy();
    }

    public override IEnumerator GraphicalSolve(params int[] values) {

        //SmartClone();

        //int count = 0;
        //foreach (Waypoint wp in inputWPs)
        //{
        //    wp.AddName();
        //    if (!wp.passenger && count > 0)
        //    {
        //        wp.ReceiveVec(Items.NewData(47), 0);
        //    }
        //    ++count;
        //}


        StartCoroutine(SetState(2, Settings.realCountDown));

        //foreach (LinkContainer sendL in sendLinks)
        //{
        //    //sendL.SmartClone();
        //    sendL.Show(true);
        //}

        // rotate switch after vars have left;
        StartCoroutine(DelaySwitch(Settings.realCountDown));

        cycler = StartCoroutine(Cycle());

        //CallSC gc = (CallSC)source;
        //List<Vector> smartVarList = new List<Vector>();
        //for (int i = 0; i < gc.Args.Count; ++i)
        //{
        //    smartVarList.Add(Items.NewData(gc.Args[i]));
        //}

        ////// send all vars to new clone of receiverIO;
        //int count = 0;
        //foreach (LinkContainer sendL in sendLinks)
        //{
        //    smartVarList[count].Toggle(false, Settings.countDown);
        //    if (count == sendLinks.Count - 1)
        //        yield return sendL.StartCoroutine(sendL.SendAB(smartVarList[count], Settings.countDown * Settings.longDMult));
        //    else
        //        sendL.StartCoroutine(sendL.SendAB(smartVarList[count], Settings.countDown * Settings.longDMult));
        //    count++;
        //}

        yield return null;
    }

    public override IEnumerator GraphicalReturn(params int[] values) {
        //receiverIO.ioFunct.AutoDestroy();

        //was checking name != sysio
        //if (ioFunct.parentFDGC.parentObj)
        //{
        //    SmartReturn();
        //}

        //StopCoroutine(Cycle());
        yield return null;
    }

    public void Mirror() {
        right = false;
        routingWPs[1].transform.localPosition = new Vector3(-varD1, 0f, -varD1 * .5f);
        spinRot = -90f;
        spinner.transform.localRotation = Quaternion.Euler(new Vector3(0f, -180f, 0f));
        //label.alignment = TextAnchor.MiddleRight;
        // label.transform.localPosition = new Vector3(-varD1 * .5f - .5f * Settings.globalScale, 0f, -varD1 * .5f - 1f * Settings.globalScale);

    }

    public override void Select(bool select) {
        if (receiverIO) {
            if (select) {
                receiverIO.ioFunct.StartCoroutine(receiverIO.ioFunct.SetState(2, Settings.countDown));
                myEscLG.Establish();
                myEscLG.StartCoroutine(myEscLG.Blink());
                labelText = Items.NewText(name, false, 20, TextAnchor.MiddleLeft, true);
                labelText.transform.SetParent(transform, false);
                labelText.transform.localPosition = new Vector3(7f * Settings.globalScale, 0f, -7f * Settings.globalScale);
                //myEscLG.StartCoroutine(myEscLG.SetState(2, Settings.countDown));
            }
            else {
                receiverIO.ioFunct.StartCoroutine(receiverIO.ioFunct.SetState(1, Settings.countDown));
                myEscLG.Clear();
                Destroy(labelText.gameObject);
                labelText = null;
                //myEscLG.StartCoroutine(myEscLG.SetState(1, Settings.countDown));
            }
        }
        base.Select(select);
    }

    public override void AutoDestroy() {
        throw new System.NotSupportedException();
        /*
        ioFunct.parentFDGC.parentMem.callFuncts.Remove(this);
        escapeWP.AutoDestroy();
        receiverIO.ioFunct.CallerList.Remove(this);
        base.AutoDestroy();
        */
    }

    public void AddInpWPs(int numInp) {
        Waypoint newInp;
        StraightLink sL;
        for (int ii = 0; ii < numInp; ii++) {
            newInp = Items.NewWaypoint(true, "I", false);
            AddWaypoint(newInp, new Vector3(spacing * (-(float)numInp / 2f + ii + .5f), 0f, -varD1 - 2f * Settings.globalScale), "I");

            sL = Items.NewStraightLink(routingWPs[0], newInp, transform);
            internalLinks.Add(sL);
            newInp.myReceiveLink = sL;

        }
        totalInp--;
    }

    // ANIMATION Functions; 
    public override void Exploder(float lerp) {
        // override base so as not to move Routing WPs;
        foreach (Waypoint inpWP in inputWPs) // line or zero for inputs;
            inpWP.MoveTo(Vector3.Lerp(exp ? Vector3.zero : inpWP.homePos, exp ? inpWP.homePos : Vector3.zero, lerp));

        // identify selfIndex to determine spacing from zero;
        float spc = -1f * Settings.globalScale;
        float xV = -1f;
        float zV = 1f;
        float selfInd;
        if (!routingWPs[1].escUp) {
            xV = 1f;
            selfInd = routingWPs[1].intInd - 1;
        }
        else
            selfInd = routingWPs[1].extInd;

        // determine positions;
        Vector3 rou0Collapse = new Vector3(spc * selfInd * xV, 0f, spc * selfInd * zV);
        Vector3 rou1Collapse = new Vector3(10f * Settings.globalScale - spc * selfInd * zV, 0f, spc * selfInd * zV);
        Vector3 tipPos = Vector3.zero;
        if (routingWPs[1].myTip)
            tipPos = new Vector3(transform.InverseTransformPoint(routingWPs[1].myTip.transform.position).x, 0f, -varD1 * .5f);

        // move rou0 to exp or collapse;
        routingWPs[0].MoveTo(Vector3.Lerp(exp ? rou0Collapse : routingWPs[0].homePos, exp ? routingWPs[0].homePos : rou0Collapse, lerp));

        if (!routingWPs[1].escUp) // move escWP to exp or collapsed position;
            routingWPs[1].MoveTo(Vector3.Lerp(exp ? rou0Collapse : tipPos, exp ? tipPos : rou0Collapse, lerp));
        else
            routingWPs[1].MoveTo(Vector3.Lerp(exp ? rou1Collapse : tipPos, exp ? tipPos : rou1Collapse, lerp));
    }

    IEnumerator DelaySwitch(int passCD) {
        // wait;
        for (int ii = passCD; ii > 1; ii--) {
            //  yield return new WaitForFixedUpdate();
            yield return null;
        }

        // on complete;
        StartCoroutine(Switch(Settings.realCountDown));

    }

    IEnumerator Switch(int passCD) {
        // animate;
        Quaternion final = Quaternion.Euler(new Vector3(0f, spinRot, 0f));
        for (int ii = passCD; ii > 1; ii--) {
            spinner.transform.localRotation = Quaternion.Lerp(spinner.transform.localRotation, final, (float)(passCD - ii) / passCD);
            //  yield return new WaitForFixedUpdate();
            yield return null;
        }

        // on complete;
        spinner.transform.localRotation = final;

    }

}

