using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

public class IOGC : Function {

    // Persistent Objects;
    GameObject ioFlipL, ioFlipR;
    public Link[] entryLinksL = new Link[5];
    public Link[] entryLinksR = new Link[5];

    // External;
    public FunctionDeclGC parentFDGC;
    public List<CallGC> CallerList = new List<CallGC>(); // list of call functions referencing this;
    public ProgramSC sysIOPSC;

    // State Vars;
    bool open = true;
    bool expa = false;
    public bool fullSize = true;

    // Calibration Vars;
    float expaSep = 3f * Settings.globalScale;
    float compSep = 0f;
    float inR = Settings.varD1 / 3f;
    float thick = .3f * Settings.globalScale;
    float retPad = 5f * Settings.globalScale;
    Vector3[] rotAngs = new Vector3[2] { new Vector3(60, -60, -120), new Vector3(120, -120, -120) };
    Vector3 fullScale;
    Vector3 smallScale;
    Vector3 fromScale;

    // INIT Functions;
    public IOGC() {
        backType = 0;
        smallScale = new Vector3(.2f * inR, .2f * thick, .2f * inR);
        fullScale = new Vector3(1f * inR, 1f * thick, 1f * inR);

        totalInp = 0;
    }

    public override void DrawBase() {

        GameObject backGO = Instantiate(Shapes.Circ);
        Back back = backGO.GetComponent<Back>();

        boundingBox = back.boundingBox;
        boundingBox.transform.SetParent(baseGO.transform, false);

        foreach (Polygon outline in back.outlines) {
            outline.transform.SetParent(baseGO.transform, false);
            outline.colorList = outlineColorList;
            outlineModels.Add(outline);
        }

        foreach (Polygon flatBase in back.flatBases) {
            flatBase.transform.SetParent(baseGO.transform, false);
            flatBase.colorList = backColorList;
            backModels.Add(flatBase);
        }

        Destroy(backGO);
    }

    public override void BuildWPsAndLinks() {
        // drop route WP;
        AddWaypoint(Items.NewWaypoint(true, "I", false), new Vector3(0f, 0f, -inR - 5f * Settings.globalScale), "I");

        // return WP (larger label);
        AddWaypoint(Items.NewWaypoint(true, "U", true), new Vector3(0f, 0f, inR + 3f * Settings.globalScale), "U");
        returnWP.labelText.SetFont(System.Convert.ToInt16(40f * Settings.secSizeMult * 10f));
        returnWP.labelText.GetComponent<RectTransform>().localPosition.Set(returnWP.labelText.transform.localPosition.x, 1f * Settings.globalScale, 0f);
        returnWP.Show(true, true, true);

        StraightLink mainLink = Items.NewStraightLink(returnWP, inputWPs[0], wpsAndLinksGO.transform);
        internalLinks.Add(mainLink);
    }

    public void PrepForMemIntegration() {
        // 0 - 1 L and R entry WPs;
        AddWaypoint(Items.NewWaypoint(false, "O", false), new Vector3(-inR, 0f, inR + 5f * Settings.globalScale), "O");
        AddWaypoint(Items.NewWaypoint(false, "O", false), new Vector3(inR, 0f, inR + 5f * Settings.globalScale), "O");

        // L and R entry links;
        StraightLink entryLink = Items.NewStraightLink(routingWPs[0], returnWP, transform);
        entryLink.Show(false, false);
        entryLinksL[0] = entryLink;

        entryLink = Items.NewStraightLink(routingWPs[1], returnWP, transform);
        entryLink.Show(false, false);
        entryLinksR[0] = entryLink;

        // 2 - 3 Recursive entry WPs;
        AddWaypoint(Items.NewWaypoint(false, "O", false), new Vector3(-inR, 0f, inR + 8f * Settings.globalScale), "O");
        AddWaypoint(Items.NewWaypoint(false, "O", false), new Vector3(inR, 0f, inR + 8f * Settings.globalScale), "O");

        // recursive entry links (Straight);
        entryLink = Items.NewStraightLink(routingWPs[2], routingWPs[0], transform);
        entryLink.Show(false, false);
        entryLinksL[1] = entryLink;

        entryLink = Items.NewStraightLink(routingWPs[3], routingWPs[1], transform);
        entryLink.Show(false, false);
        entryLinksR[1] = entryLink;

        // 4 - 5 External entry WPs;
        AddWaypoint(Items.NewWaypoint(false, "O", false), new Vector3(-inR, 0f, inR + 10f * Settings.globalScale), "O");
        AddWaypoint(Items.NewWaypoint(false, "O", false), new Vector3(inR, 0f, inR + 10f * Settings.globalScale), "O");

        // External entry links (Striaight);
        entryLink = Items.NewStraightLink(routingWPs[4], routingWPs[2], transform);
        entryLink.Show(false, false);
        entryLinksL[2] = entryLink;

        entryLink = Items.NewStraightLink(routingWPs[5], routingWPs[3], transform);
        entryLink.Show(false, false);
        entryLinksR[2] = entryLink;

    }

    public override void DrawMachinery() {
        // draw flippers and place in containers;
        ioFlipL = new GameObject();
        ioFlipL.name = "IOFlipL";
        ioFlipL.transform.parent = baseGO.transform;
        NewHalf(ioFlipL);

        ioFlipR = new GameObject();
        ioFlipR.name = "IOFlipR";
        ioFlipR.transform.parent = baseGO.transform;
        NewHalf(ioFlipR);

        base.DrawMachinery();
    }

    // ACTION Functions;
    public override IEnumerator GraphicalSolve(params int[] values) {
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

    public override IEnumerator GraphicalReturn(params int[] values) {
        StartCoroutine(SetState(1, Settings.realCountDown));
        //if (returnLinks.Count > 0)
        //{
        //    returnWP.transform.parent = returnLinks[0].transform;
        //    returnWP.SendVec(Settings.countDown * Settings.longDMult);
        //}


        // remove from parent fC and collapse base if last solve state;

        yield return null;
    }

    public void FullSize(bool passFull, Animation anim) {
        fullSize = passFull;

        // set values;
        fromScale = backModels[0].transform.localScale;
        retPad = 5f * Settings.globalScale * .2f;

        // show / hide label & wp;
        returnWP.Show(passFull, false, passFull);
        inputWPs[0].Show(passFull, false, false);

        if (passFull) // on explode start - set spacing;
            retPad = 5f * Settings.globalScale;
        else {
            // on collapse start - deactivate BB;
            boundingBox.gameObject.SetActive(false);

            // hide models;
            outlineModels[0].gameObject.SetActive(false);
            foreach (Polygon mach in machineModels)
                mach.gameObject.SetActive(false);

            internalLinks[0].Show(false, true);
        }

        // set position of params;
        inputWPs[0].MoveTo(new Vector3(0f, 0f, -inR - retPad));
        ExpandInps(false, anim);

        if (anim != null) {
            anim.lerperList.Add(FullSizer);
            anim.onCompleteList.Add(SizerComplete);
        }
        else {
            FullSizer(1f);
            SizerComplete();
        }

    }

    void FullSizer(float lerp) {
        // scale back and move all rouWPs from to zero to homePos;
        backModels[0].transform.localScale = Vector3.Lerp(fromScale, fullSize ? fullScale : smallScale, lerp);
        foreach (Waypoint rouWP in routingWPs)
            rouWP.MoveTo(Vector3.Lerp(fullSize ? Vector3.zero : rouWP.homePos, fullSize ? rouWP.homePos : Vector3.zero, lerp));

    }

    void SizerComplete() {
        if (fullSize) {
            // on explode complete - enable BB;
            boundingBox.gameObject.SetActive(true);

            // show models;
            outlineModels[0].gameObject.SetActive(true);
            foreach (Polygon mach in machineModels)
                mach.gameObject.SetActive(true);

            internalLinks[0].Show(true, true);
        }
    }

    public override void Select(bool select) {
        base.Select(select);

        if (select) {
            // explode if collapsed / collapse if exploded;            
            Animation newAnim = new Animation();
            parentFDGC.Explode(!parentFDGC.exp, true, false, newAnim);
            //      parentFDGC.parentObj.parentObjGroup.Retract(parentFDGC.parentObj, newAnim);

            StartCoroutine(newAnim.Animate(0, Settings.countDown));
        }

        if (baseF)
            returnWP.labelText.gameObject.SetActive(true); // (De)activate and blink IO's return link;

    }

    public Waypoint AddInput(string passName) {
        Waypoint newInpWP = Items.NewWaypoint(true, passName, false);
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
            //  yield return new WaitForFixedUpdate();
            yield return null;
        }

        // on complete;
        Toggler(1f);
        if (!open)
            cycler = StartCoroutine(Cycle());

    }

    public void ShowLinks(bool passShown) {
        foreach (LinkGroup lg in myReturnLGs)
            lg.Show(passShown);

    }

    void SendVars() {
        // send all vars into funct;

        if (expa)
            Discharge(40);

        // setup IO for return route;
        varList.Clear();
        totalInp = 1;
    }

    // ANIMATION Functions;
    public void ExpandInps(bool passEx, Animation anim) {
        expa = passEx;

        if (expa) {
            entryLinksL[0].Show(false, false);
            entryLinksR[0].Show(false, false);
            for (int ii = 1; ii < inputWPs.Count; ii++)
                inputWPs[ii].Show(true, false, true);

        }

        if (anim != null) {
            anim.lerperList.Add(Expander);
            anim.onCompleteList.Add(ExpandComplete);
        }
        else {
            Expander(1f);
            ExpandComplete();
        }
    }

    void ExpandComplete() {
        if (!expa) {
            for (int ii = 1; ii < inputWPs.Count; ii++)
                inputWPs[ii].Show(false, false, false);

            if (parentFDGC.parentMem) {
                if (entryLinksL[0].myLGs.Count > 0) {
                    entryLinksL[0].Show(true, false);
                    if (entryLinksL[0].gameObject.activeInHierarchy)
                        entryLinksL[0].StartCoroutine(entryLinksL[0].SetState(entryLinksL[0].Clones[0], 1, 0));
                }
                if (entryLinksR[0].myLGs.Count > 0) {
                    entryLinksR[0].Show(true, false);
                    if (entryLinksR[0].gameObject.activeInHierarchy)
                        entryLinksR[0].StartCoroutine(entryLinksR[0].SetState(entryLinksR[0].Clones[0], 1, 0));
                }
            }
        }
    }

    void Expander(float lerp) {
        float mySep = compSep;
        float pad = 0f;
        if (expa) {
            mySep = expaSep;
            pad = 7f * Settings.globalScale;
        }

        // expand input waypoints in long line or collapse in short line;
        Vector3 prevWPpos = new Vector3(0, 0f, inR * .5f + retPad + pad);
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

        // move routing WPs to either expanded or home positions;
        if (expa && lerp >= 1f)
            parentFDGC.SortAllLists();

    }

    public override void Exploder(float lerp) {
        // blank overwrite;
    }

    void Toggler(float tlerp) {
        int ind = 0;
        if (!open)
            ind = 1;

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

        Polygon flatBase = Items.NewPoly(false);
        flatBase.Extrude(skinList, indList, machThick, false);
        flatBase.transform.parent = addTo.transform;
        machineModels.Add(flatBase);

        flatBase.transform.Translate(Vector3.back * .5f * Settings.globalScale);
    }
}
