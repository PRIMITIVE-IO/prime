using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

public class IOFunct : Function {

    // Persistent Objects;
    GameObject ioFlipL;
    GameObject ioFlipR;
    public FunctCont parentFunctCont;
    public List<LinkContainer> InpLinks = new List<LinkContainer>();  // links feeding into function;
    public List<CallFunct> CallerList = new List<CallFunct>(); // list of call functions referencing this;
    LinkContainer centRetLink;

    //public Waypoint escapeWaypoint;

    // State Vars;
    bool open = true;
    bool expa = false;

    // Calibration Vars;
    float expaSep = 3f;
    float compSep = 0f;
    float inR = Settings.varD1 / 3f;
    float retPad = 5f;
    Vector3[] rotAngs = new Vector3[2] { new Vector3(60, -60, -120), new Vector3(120, -120, -120) };

    // INIT Functions;
    void Awake() {
        backType = 0;
        // drop route WP;
        AddWaypoint(Items.NewWaypoint(true, "I"), new Vector3(0f, 0f, -inR - 5f), "I");
        totalInp = 0;

        // return WP (larger label);
        AddWaypoint(Items.NewWaypoint(true, "U"), new Vector3(0f, 0f, inR + 3f), "U");
        returnWP.labelText.Size = 40f * Settings.mainSizeMult;
        returnWP.labelText.transform.localPosition = new Vector3(returnWP.labelText.transform.localPosition.x, 0f, 40f * .05f);
        returnWP.Show(true, true, true);

        LinkContainer retLink = Items.NewLinkContainer(baseF);
        retLink.LinkAB(inputWPs[0], returnWP);
        retLink.Show(false);

        // L and R entry WPs;
        AddWaypoint(Items.NewWaypoint(false, "O"), new Vector3(-inR, 0f, inR + 5f), "O");
        routingWPs[0].bundleRoutes = true;
        AddWaypoint(Items.NewWaypoint(false, "O"), new Vector3(inR, 0f, inR + 5f), "O");
        routingWPs[1].bundleRoutes = true;


        centRetLink = Items.NewLinkContainer(baseF);
        centRetLink.LinkAB(inputWPs[0], returnWP);


        //Waypoint escapeWP = Items.NewWaypoint(false, "Escape" + name.ToString());
        
        
        //float parAng = Mathf.Atan(routing1Pos.x / parentFunctCont.parentMem.memR) * 180f / Mathf.PI;
        //float alpha = (parentFunctCont.transform.localEulerAngles.y - parAng) * Mathf.PI / 180f;
        
        //escapeWP.transform.localPosition =  new Vector3(-parentFunctCont.parentMem.memR * Mathf.Sin(alpha), 0f, parentFunctCont.parentMem.memR * Mathf.Cos(alpha));

    }

    void Start() {
        // rename label after parent functC has been init;
        returnWP.labelText.Text = parentFunctCont.name;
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
    public override IEnumerator GraphicalSolve(SemanticController source)
    {
        //yield return StartCoroutine(SetState(2, Settings.countDown));

        //if (open)
        //{
        //    StartCoroutine(Toggle(false, Settings.countDown));

        //    //int count = 0;
        //    //foreach (Waypoint inpWP in inputWPs)
        //    //{
        //    //    if (count > 0)
        //    //    {
        //    //        if (expa)
        //    //        {
        //    //            inpWP.SendVec(Settings.countDown * Settings.midDMult);
        //    //        }
        //    //        else
        //    //        {
        //    //            inpWP.SendVec(0); // drop vectors immediately;
        //    //        }
        //    //    }
        //    //    count++;
        //    //}
        //    StartCoroutine(SetState(2, 0));
        //}
        yield return null;
    }

    public override IEnumerator GraphicalReturn(SemanticController source)
    {

        StartCoroutine(SetState(1, Settings.countDown));
        //if (returnLinks.Count > 0)
        //{
        //    returnWP.transform.parent = returnLinks[0].transform;
        //    returnWP.SendVec(Settings.countDown * Settings.longDMult);
        //}


        // remove from parent fC and collapse base if last solve state;
        if (parentFunctCont.parentFC)
        {
            if (parentFunctCont.parentFC.functCStack.Count == 1)
            {
                parentFunctCont.parentFC.Explode(false, true, Settings.countDown, false, false);
            }
        }
        yield return null;
    }
    
    public override void Select(bool select) {
        base.Select(select);
        int newState = 1;
        if (select) {
            // explode if collapsed / collapse if exploded;
            newState = 2;
            parentFunctCont.Explode(!parentFunctCont.exp, true, Settings.countDown, false, false);
        }

        if (baseF) {
            // (De)activate and blink IO's return link;
            if (returnWP.myReceiveLink) {
                StartCoroutine(returnWP.myReceiveLink.SetState(newState, Settings.countDown));
            }
            returnWP.labelText.gameObject.SetActive(true);
            if (select) {
                StartCoroutine(returnWP.myReceiveLink.Blink(Settings.countDown));
            }
        }
    }

    public Waypoint AddInput(string passName) {
        Waypoint newInpWP = Items.NewWaypoint(true, passName);
        AddWaypoint(newInpWP, Vector3.zero, "I");
        newInpWP.OrientName(1);
        newInpWP.transform.localEulerAngles = new Vector3(0f, -60f, 0f);
        newInpWP.SetToReceive(0);
        return newInpWP;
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
        foreach (Waypoint inpWP in inputWPs) {
            if (count > 0) {
                if (expa) {
                    inpWP.SendVec(Settings.countDown * Settings.midDMult);
                }
                else {
                    inpWP.SendVec(0); // drop vectors immediately;
                }
            }
            count++;
        }        

        if (expa) {
            StartCoroutine(Discharge(40));
        }
#warning may cause problems
        //else {
        //    // instantly solve each sub Function;
        //    foreach (Function subF in parentFunctCont.monadList) {
        //        if (subF.totalInp == subF.varList.Count) {
        //            subF.Solve();
        //        }
        //    }
        //}

        // setup IO for return route;
        varList.Clear();
        InpLinks.Clear();
        totalInp = 1;
    }

    // ANIMATION Functions;
    public IEnumerator ExpandInps(bool passEx, int passCD) {
        expa = passEx;

        // animate;
        for (int ii = passCD; ii > 1; ii--) {
            Expander((float)(passCD - ii) / passCD);
            yield return new WaitForFixedUpdate();
        }

        // on complete;
        Expander(1f);
    }

    void Expander(float lerp) {
        float mySep = compSep;
        if (expa) {
            mySep = expaSep;
        }

        // expand input waypoints in long line or collapse in short line;
        Vector3 prevWPpos = new Vector3(0, 0f, inR * .5f + retPad);
        int count = 0;
        foreach (Waypoint wp in inputWPs) {
            if (count > 0) {
                wp.MoveTo(Vector3.Lerp(wp.transform.localPosition, new Vector3(0f, prevWPpos.y, prevWPpos.z + mySep), lerp));
                prevWPpos = wp.transform.localPosition;
            }
            count++;
        }

        // move return wp to top of inp wp stack;
        if (inputWPs.Count > 1) {
            Vector3 toPos = inputWPs[inputWPs.Count - 1].transform.localPosition;
            returnWP.MoveTo(Vector3.Lerp(returnWP.transform.localPosition, new Vector3(0f, 0f, toPos.z + mySep), lerp));
        }

        if (expa) {
            routingWPs[0].transform.localPosition = Vector3.Lerp(routingWPs[0].transform.localPosition, new Vector3(-inR, 0f, inR + 10f), lerp);
            routingWPs[1].transform.localPosition = Vector3.Lerp(routingWPs[1].transform.localPosition, new Vector3(inR, 0f, inR + 10f), lerp);
        }
        else {
            routingWPs[0].transform.localPosition = Vector3.Lerp(routingWPs[0].transform.localPosition, new Vector3(-inR, 0f, inR + 5f), lerp);
            routingWPs[1].transform.localPosition = Vector3.Lerp(routingWPs[1].transform.localPosition, new Vector3(inR, 0f, inR + 5f), lerp);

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

        Polygon flatBase = Items.NewPoly(true);
        flatBase.Draw3DPoly(skinList, indList);
        flatBase.transform.parent = addTo.transform;
        machineModels.Add(flatBase.rend);

        flatBase.transform.Translate(Vector3.back * .5f);
    }
}
