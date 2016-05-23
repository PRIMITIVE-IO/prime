using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/* FUNCTION CONTAINER is a container for sets of Functions;
 * Total height and position of IO function is controlled. 
 * Organizes functions in patterend arrangement;
 * Cloned fC's are stacked on one another to simulate call stacks in functional or OOP;
 */

public class FunctionDeclGC : GraphicalController {

    // Persistent Objects;
    public FunctionDeclSC fdsc;
    public LinkController LC;
    public List<Monad> monadList = new List<Monad>(); // all computable monads in fC (no data);
    List<List<Monad>> bracketList = new List<List<Monad>>(); // levels of dependence;
    public List<CallGC> callList = new List<CallGC>();
    public List<CircleLink> bridgeLinks = new List<CircleLink>();
    public Waypoint[] routingWPs = new Waypoint[6];
    GameObject urWPCont;
    GameObject ulWPCont;
    GameObject lrWPCont;
    GameObject llWPCont;

    // Escape channel waypoint lists;
    List<List<Waypoint>> escWPsR = new List<List<Waypoint>>(); // Call.routingWP[1] on RHS;
    List<List<Waypoint>> escWPsL = new List<List<Waypoint>>(); // Call.routingWP[1] on LHS;
    List<Waypoint> escTipWPsR = new List<Waypoint>(); // tip of channel before routingWP[1];
    List<Waypoint> escTipWPsL = new List<Waypoint>(); // tip of channel before routingWP[0];
    List<Waypoint> allTipWP = new List<Waypoint>();

    // Recursive channel waypoint lists;
    public List<Waypoint> recWPsR = new List<Waypoint>(); // Call.routingWP[1] on RHS;
    public List<Waypoint> recWPsL = new List<Waypoint>(); // Call.routingWP[1] on LHS;

    public Membrane parentMem; // if cloned -> base mem;
    public ObjectGC parentObj;
    public IOGC ioFunct;

    // State vars;
    int state;
    bool open;
    public bool exp = false; // functionC is collapsed or exploded;
    public bool setFanAng;
    public bool baseFC;

    // Vars;
    public float H; // height of function (z);
    public float posW = 0f; // width of function (x);
    public float negW = 0f;
    public float collapsedW = 10f * Settings.globalScale;
    public float currRW = 10f * Settings.globalScale;
    public float currLW = -10f * Settings.globalScale;
    bool hDet = false;
    public int conScore = 0;
    public bool inactive = true;

    public Vector3 ioToPos;
    public Vector3 ioFromPos;

    // INIT Functions;    
    public void BuildFunction() {
        shown = true;
        ioFunct.Build();
        ioFunct.StartCoroutine(ioFunct.Toggle(true, 0));
        //  Dictionary<ExprSC, int> placement = new Dictionary<ExprSC, int>();


        if (parentObj) {
            PrepForMemIntegration();
            if (fdsc.priv)
                parentObj.privMem.IntegrateFDGCtoMem(this);
            else {
                parentObj.pubMem.IntegrateFDGCtoMem(this);
                LowerMemIntegration();
            }
        }

    }

    void PrepForMemIntegration() {
        ioFunct.PrepForMemIntegration();

        urWPCont = new GameObject();
        ulWPCont = new GameObject();
        urWPCont.name = "UR_wpCont";
        ulWPCont.name = "UL_wpCont";
        urWPCont.transform.SetParent(transform, false);
        ulWPCont.transform.SetParent(transform, false);

        // 0 - 1 Side external bypass WPs;
        routingWPs[0] = Items.NewWaypoint(false, "O-LBypass", false);
        routingWPs[1] = Items.NewWaypoint(false, "O-RBypass", false);

        routingWPs[0].rhs = false;
        routingWPs[1].rhs = true;

        routingWPs[0].myTipGroup = ulWPCont;
        routingWPs[1].myTipGroup = urWPCont;

        routingWPs[0].myEscFC = this;
        routingWPs[1].myEscFC = this;

        routingWPs[0].myParentIO = ioFunct;
        routingWPs[1].myParentIO = ioFunct;

        // recursive rouWPs;
        routingWPs[4] = Items.NewWaypoint(false, "O-LRecursive", false);
        routingWPs[5] = Items.NewWaypoint(false, "O-RRecursive", false);

        routingWPs[4].rhs = false;
        routingWPs[5].rhs = true;

        routingWPs[4].myParentIO = ioFunct;
        routingWPs[5].myParentIO = ioFunct;

        routingWPs[4].transform.SetParent(ulWPCont.transform, false);
        routingWPs[5].transform.SetParent(urWPCont.transform, false);

        routingWPs[4].transform.Translate(Vector3.back * 2f * Settings.globalScale);
        routingWPs[5].transform.Translate(Vector3.back * 2f * Settings.globalScale);

        recWPsR.Add(routingWPs[5]);
        recWPsL.Add(routingWPs[4]);

        // bridge Link;
        CircleLink bridgeLink = Items.NewCircleLink(routingWPs[0], routingWPs[1], this, transform);
        bridgeLinks.Add(bridgeLink);
        bridgeLink.Show(false, false);
        routingWPs[0].myMemLink = bridgeLink;

        bridgeLink = Items.NewCircleLink(routingWPs[1], routingWPs[0], this, transform);
        bridgeLinks.Add(bridgeLink);
        bridgeLink.Show(false, false);
        routingWPs[1].myMemLink = bridgeLink;

        // Side recursive entry links (Circle);
        CircleLink circEntryLink = Items.NewCircleLink(routingWPs[4], ioFunct.routingWPs[2], ioFunct, ulWPCont.transform);
        circEntryLink.Show(false, false);
        ioFunct.entryLinksL[3] = circEntryLink;

        circEntryLink = Items.NewCircleLink(routingWPs[5], ioFunct.routingWPs[3], ioFunct, urWPCont.transform);
        circEntryLink.Show(false, false);
        ioFunct.entryLinksR[3] = circEntryLink;

        // Side external bypass links (Circle) -> Left to Right;
        circEntryLink = Items.NewCircleLink(routingWPs[0], ioFunct.routingWPs[4], ioFunct, ulWPCont.transform);
        circEntryLink.Show(false, false);
        ioFunct.entryLinksL[4] = circEntryLink;

        circEntryLink = Items.NewCircleLink(routingWPs[1], ioFunct.routingWPs[5], ioFunct, urWPCont.transform);
        circEntryLink.Show(false, false);
        ioFunct.entryLinksR[4] = circEntryLink;

        ioFunct.StartCoroutine(ioFunct.SetState(1, 0));
        ioFunct.StartCoroutine(ioFunct.Toggle(true, 0));

    }

    void LowerMemIntegration() {
        lrWPCont = new GameObject();
        llWPCont = new GameObject();
        lrWPCont.name = "LR_wpCont";
        llWPCont.name = "LL_wpCont";
        lrWPCont.transform.SetParent(transform, false);
        llWPCont.transform.SetParent(transform, false);

        // 10 - 11 bottom internal WPs;
        routingWPs[2] = Items.NewWaypoint(false, "O-LInternal", false);
        routingWPs[3] = Items.NewWaypoint(false, "O-RInternal", false);

        routingWPs[2].rhs = false;
        routingWPs[3].rhs = true;

        routingWPs[2].escUp = false;
        routingWPs[3].escUp = false;

        routingWPs[2].myTipGroup = llWPCont;
        routingWPs[3].myTipGroup = lrWPCont;

        routingWPs[2].myEscFC = this;
        routingWPs[3].myEscFC = this;

        routingWPs[2].myParentIO = ioFunct;
        routingWPs[3].myParentIO = ioFunct;

        routingWPs[2].transform.SetParent(parentMem.wpsAndLinks.transform, false);
        routingWPs[3].transform.SetParent(parentMem.wpsAndLinks.transform, false);


    }

    void LoadInFunctions() {
        // begin recursive load function;
        BuildExprRec(fdsc.Expr, 0);

        // Clean up functionC contents;
        Comb();

        /*
        foreach(CallGC callF in newFC.callList)
            if (transform.InverseTransformPoint(callF.transform.position).x < 0f)
                callF.Mirror();
                */

        // Link Internally;
        LinkIntraFunction(fdsc.Expr, fdsc.LC);
    }

    void BuildExprRec(ExprSC esc, int ind) {
        //should definitely start at Expr, 0,0
        Waypoint attachWP = null;
        if (esc.transform.parent.GetComponent<Monad>())
            attachWP = esc.transform.parent.GetComponent<Monad>().inputWPs[ind];
        else if (esc.transform.parent.GetComponent<FunctionDeclGC>())
            attachWP = esc.transform.parent.GetComponent<FunctionDeclGC>().ioFunct.inputWPs[0];

        if (esc is ExprListSC) {
            ExprListSC cast = (ExprListSC)esc;

            // build and attach to parent WP;
            if (cast.Children.Count == 0)
                return;
            else if (cast.ST.Contains(cast.symb, cast.scope)) {
                //ultimately need to add several
                // build user defined expression;
                CallGC callF = (CallGC)cast.GC;
                callF.Build();
                if (attachWP)
                    callF.AttachTo(attachWP);

                // attach and wait for IOLink to establish connection;
                if (parentMem)
                    parentMem.callFuncts.Add(callF);
            }
            else {
                // build library expression;
                ExprListGC tempF = (ExprListGC)cast.GC;
                tempF.Build();
                if (attachWP)
                    tempF.AttachTo(attachWP);
            }

            // continue recursion downwards;
            if (cast.GetComponent<CompSC>()) {
                // add 5 channels for Comp Function;
                BuildExprRec(cast.Children[1], 0);
                BuildExprRec(cast.Children[2], 1);
                BuildExprRec(cast.Children[3], 2);
                BuildExprRec(cast.Children[4], 4);
                BuildExprRec(cast.Children[5], 3);
            }
            else {
                if (!cast.ST.LibContains(cast.symb)) {
                    // user defined expression -> recurse through all children;
                    BuildExprRec(cast.Children[0], 0);
                    for (int i = 1; i < cast.Children.Count; ++i)
                        BuildExprRec(cast.Children[i], i);
                }
                else { // library function;
                    for (int i = 1; i < cast.Children.Count; ++i)
                        BuildExprRec(cast.Children[i], i - 1);
                }
            }
        }
        else if (esc is ExprVarSC) {
            // do nothing;
        }
        else if (esc is ExprLiteralSC) {
            ExprLiteralSC cast = (ExprLiteralSC)esc;

            DataVec dV = cast.GetComponent<DataVec>();
            dV.Build();

            if (attachWP)
                dV.AttachTo(attachWP);

        }
        else if (esc is ExprLetSC) {
            ExprLetSC cast = (ExprLetSC)esc;

            int i = 0;
            BuildExprRec(cast.Expr, i);
            foreach (var binding in cast.Bindings) {
                BuildExprRec(binding.Value, i);
                ++i;
            }

        }
        else throw new System.Exception("I'm confused.");


    }

    void LinkIOInputToVar(Waypoint inp1, Waypoint inp2) {

        //   inp1.labelText.text = inp1.name;
        inp2.name = inp1.name;
        //inp2.labelText.text = inp1.labelText.text;

        LinkGroup varToIOLG = Items.NewLinkGroup("VarToIO");
        varToIOLG.transform.SetParent(ioFunct.transform);
        ioFunct.mySendLGs.Add(varToIOLG);
        varToIOLG.routeSeq.Add(inp2);
        LinkUp(varToIOLG, inp2);

        varToIOLG.routeSeq.Add(inp1);
    }

    void LinkUp(LinkGroup lG, Waypoint passWP) {
        if (passWP.parent.name == "IO")
            return;
        if (passWP.myReceiveLink) {
            lG.AddLink(passWP.myReceiveLink, false, true);
            LinkUp(lG, passWP.myReceiveLink.From);
        }

    }

    public void LinkIntraFunction(ExprSC parent, LinkController LC) {
        // traverse function expressions and link child to parent;
        if (parent is ExprLetSC) {
            ExprLetSC cast = parent as ExprLetSC;

            //link parent's child and bindings
            LinkIntraFunction(cast.Expr, LC);
            foreach (var binding in cast.Bindings)
                LinkIntraFunction(binding.Value, LC);

            //link parent to its child
            // write this...? -> was warning ("not doing this");

        }
        else if (parent is ExprListSC) {
            ExprListSC cast = parent as ExprListSC;

            for (int i = 1; i < cast.Children.Count; ++i) {
                if (!(cast.Children[i] is ExprLetSC)) {
                    //link ExprVar to all of its parents;
                    LinkGroup lg = Items.NewLinkGroup("linkGroup:ExprVar");
                    lg.transform.SetParent(cast.GetComponent<ExprListGC>().wpsAndLinksGO.transform, false);
                    lg.parentIO = ioFunct; // reference for graphical error;

                    // RELINK
                    //   lg.Add(cast.GetComponent<ExprListGC>().inputWPs[i - 1]);
                    //     if (cast.Children[i].GetComponent<ExprListGC>())
                    //       lg.Add(cast.Children[i].GetComponent<ExprListGC>().returnWP);

                    LC.links.Add(new KeyValuePair<SemanticController, SemanticController>(cast, cast.Children[i]), lg);
                }

                //link parent's children
                LinkIntraFunction(cast.Children[i], LC);
            }
        }
    }

    // ACTION Functions;
    void SmartClone() {
        foreach (Monad mon in monadList)
            if (mon.shown && mon is ExprListGC)
                mon.GetComponent<ExprListGC>().SmartClone();
    }

    void SmartDestroy() {
        for (int i = 0; i < monadList.Count; ++i) {
            Monad m = monadList[i];
            if (m is ExprListGC)
                ((ExprListGC)m).SmartDestroy();
        }
    }

    public override IEnumerator GraphicalError() {
        yield return StartCoroutine(ioFunct.GraphicalError());
    }

    public override IEnumerator GraphicalSolve(params int[] values) {
        //if (gameObject.name != "main")
        SmartClone();
        yield return ioFunct.StartCoroutine(ioFunct.SetState(2, Settings.realCountDown));

        //ioFunct.DullOutline();
        ioFunct.cycler = ioFunct.StartCoroutine(ioFunct.Cycle());
        //        if (Settings.ExplodeSolve)
        //          Explode(true, true, 0, false);
    }

    public override IEnumerator GraphicalReturn(params int[] values) {
        ioFunct.StopCycle();
        ioFunct.StartCoroutine(ioFunct.SetState(1, 0));

        //DataVec toSend = Items.NewData(((FunctionDeclSC)source).result);

        //if (ioFunct.returnLinks.couj)
        //{
        //    ioFunct.returnLink.gameObject.SetActive(true);
        //    yield return ioFunct.returnLink.StartCoroutine(ioFunct.returnLink.SendAB(toSend, Settings.countDown * Settings.longDMult));
        //}

        // remove from parent fC and collapse base if last solve state;
        //if (parentFC)
        //{
        //    if (parentFC.functCStack.Count == 1)
        //    {
        //        parentFC.Explode(false, true, Settings.countDown, false, false);
        //    }
        //}
        SmartDestroy();

        if (ioFunct.Clones.Count == 0) {
            //   if (Settings.ExplodeSolve)
            //       Explode(false, true, 0, false);
            yield return ioFunct.StartCoroutine(ioFunct.GraphicalReturn(null));
            ioFunct.StopAllCoroutines();
            ioFunct.StartCoroutine(ioFunct.SetState(1, 0));
        }

        yield return null;
        //yield return ioFunct.GraphicalReturn(source);

    }

    public void SetState(int passState, int passCD) {
        state = passState;
        if (ioFunct.gameObject.activeInHierarchy)
            ioFunct.StartCoroutine(ioFunct.SetState(state, passCD));
    }

    void ShowAll(bool passShown) {
        foreach (Monad mon in monadList)
            mon.Show(passShown);

        ioFunct.ShowLinks(passShown);
        if (monadList.Count > 1)
            monadList[1].gameObject.SetActive(passShown);

    }

    public void ShowAllBounds(bool passShown) {
        if (ioFunct.fullSize)
            ioFunct.boundingBox.gameObject.SetActive(true);
        else
            ioFunct.boundingBox.gameObject.SetActive(false);

        Monad mon;
        for (int ii = 1; ii < monadList.Count; ii++) {
            mon = monadList[ii];
            if (mon.gameObject.activeInHierarchy && mon.boundingBox)
                mon.boundingBox.gameObject.SetActive(passShown);
        }

    }

    public void Comb() {
        // COMB;
        bracketList.Clear();
        int bracketInd;
        foreach (Monad mon in monadList) {
            if (mon.name != "IO") {
                bracketInd = mon.GetLongestRoute();

                while (bracketInd > bracketList.Count)
                    bracketList.Add(new List<Monad>());

                bracketList[bracketInd - 1].Add(mon);
            }
        }

        // Set Z and X;        
        float zPos;
        float xPos;
        Monad testMon1;
        bool reCollide = false;
        float origZPos;
        float origXPos;
        foreach (List<Monad> bracket in bracketList) {
            // CENTER X, DROP Z;
            foreach (Monad mon in bracket) {
                zPos = mon.localHomePos.z;
                origZPos = zPos;
                xPos = mon.localHomePos.x;
                origXPos = xPos;
                if (mon.returnWP && (origZPos != zPos || origXPos != xPos))
                    zPos -= 5f; // drop additional 5;

                mon.localHomePos.z = zPos;
                mon.localHomePos.x = xPos;
                mon.transform.localPosition = mon.localHomePos;
            }

            //BUBBLE X;            
            for (int ii = 0; ii < bracket.Count; ii++) {
                testMon1 = bracket[ii];
                reCollide = false;
                foreach (Monad mon in bracket) {
                    if (testMon1 != mon) { // dont collide with self;
                        while (Collision(testMon1, mon)) {
                            reCollide = true;
                            if (ioFunct.transform.InverseTransformPoint(testMon1.transform.position).x < ioFunct.transform.InverseTransformPoint(mon.transform.position).x) {
                                testMon1.transform.Translate(Vector3.left * 2f * Settings.globalScale);
                                mon.transform.Translate(Vector3.right * 2f * Settings.globalScale);
                            }
                            else {
                                testMon1.transform.Translate(Vector3.right * 2f * Settings.globalScale);
                                mon.transform.Translate(Vector3.left * 2f * Settings.globalScale);
                            }

                            // also move down diagonally;
                            testMon1.transform.Translate(Vector3.back * 2f * Settings.globalScale);
                            mon.transform.Translate(Vector3.back * 2f * Settings.globalScale);

                        }
                        testMon1.localHomePos = testMon1.transform.parent.InverseTransformPoint(testMon1.transform.position);
                        mon.localHomePos = mon.transform.parent.InverseTransformPoint(mon.transform.position);
                    }
                }
                if (reCollide)
                    ii = -1; // reset check loop;

            }
        }
    }

    public void Highlight(int passState) {
        state = passState;
        SetState(state, Settings.countDown);
        int reState = state;
        if (reState == 3)
            reState = 1;

        foreach (CallGC callF in callList) {
            // (de)highlight each callF escLG in FC;
            if (callF.myEscLG)
                if (callF.myEscLG.gameObject.activeInHierarchy) {
                    callF.myEscLG.Establish();
                    callF.myEscLG.StartCoroutine(callF.myEscLG.SetState(reState, Settings.countDown));
                    if (reState > 1)
                        callF.myEscLG.StartCoroutine(callF.myEscLG.Blink());
                    else
                        callF.myEscLG.Clear();
                }

            // (de)highlight recIO;
            if (callF.receiverIO) {
                if (!callF.receiverIO.parentFDGC.inactive)
                    callF.receiverIO.parentFDGC.SetState(reState, Settings.countDown);
                else if (reState == 1)
                    callF.receiverIO.parentFDGC.SetState(3, Settings.countDown);
                else
                    callF.receiverIO.parentFDGC.SetState(reState, Settings.countDown);
            }
        }
    }

    // EXPLODE Functions;
    public void Explode(bool passExp, bool expMem, bool passSetFanAng, Animation anim) {
        if (name == "main")
            return;

        if (!hDet)
            GetFCH();

        // set initial states;
        exp = passExp;
        open = exp;
        ioFromPos = ioFunct.transform.localPosition;
        setFanAng = passSetFanAng;

        if (exp) {
            LoadInFunctions();

            if (setFanAng)
                ShowAllBounds(true); // activate all bounds to determine spacing;            
                                     //else
                                     //  ShowAll(true); // show on explode;
        }
        else {
            //  foreach (CallGC callF in callList)
            // callF.label.gameObject.SetActive(false);

        }

        if (anim != null) {
            anim.lerperList.Add(Flipper);
            anim.lerperList.Add(Exploder);
            anim.onCompleteList.Add(ExplodeComplete);
        }
        else {
            Flipper(1f);
            Exploder(1f);
            ExplodeComplete();
        }

        // animate membrane;
        if (parentMem) {
            ioToPos = new Vector3(0f, 0f, parentMem.toMemR - parentMem.ioDrop);
            if (expMem)
                parentMem.Explode(true, true, anim);
        }

        // explode all sub functions;
        ioFunct.ExpandInps(passExp, anim);
        foreach (Monad mon in monadList)
            mon.Explode(exp, anim);

    }

    void ExplodeComplete() {
        if (!exp) {
            // destroy physical objects;
            foreach (Monad mon in monadList)
                if (mon.GetComponent<ExprListGC>())
                    mon.GetComponent<ExprListGC>().Dstroy();



        }

        if (exp) {
            // foreach (CallGC callF in callList)
            //    callF.label.gameObject.SetActive(true);

        }

    }

    void Exploder(float lerp) {
        Vector3 ioRouPos;
        int count = 0;
        foreach (Monad mon in monadList) {
            // explode / collapse expressions;
            ioRouPos = mon.transform.parent.InverseTransformPoint(ioFunct.inputWPs[0].transform.position);
            if (count > 0) {
                if (exp) // set to combed position;
                    mon.transform.localPosition = Vector3.Lerp(ioRouPos, mon.localHomePos, lerp);
                else // set to collapsed position;
                    mon.transform.localPosition = Vector3.Lerp(mon.localHomePos, ioRouPos, lerp);
            }
            else {
                if (exp) // set to combed position;
                    mon.transform.localPosition = ioRouPos;
                else // set to collapsed position;
                    mon.transform.localPosition = ioRouPos;
            }
            count++;
        }

        currLW = Mathf.Lerp(exp ? -10f * Settings.globalScale : negW, exp ? negW : -10f * Settings.globalScale, lerp);
        currRW = Mathf.Lerp(exp ? 10f * Settings.globalScale : posW, exp ? posW : 10f * Settings.globalScale, lerp);

        //SortAllLists();
    }

    // REFERENCE Functions;
    public float GetFCH() {
        // Gets accurate H info;
        // save current exp and CD -> then fully explode;
        if (hDet)
            return H;
        else
            hDet = true;

        bool origExp = exp;
        Explode(true, false, true, null);

        float zH = 0f;
        Vector3 temp;
        float w;
        int count = 0;
        foreach (Monad f in monadList) {
            if (count > 0) {
                temp = ioFunct.transform.InverseTransformPoint(f.transform.position);
                w = f.boundingBox.boxCol.size.x * .5f;
                if (temp.z < zH)
                    zH = temp.z;
                if (temp.x + w > posW)
                    posW = temp.x + w;
                if (temp.x - w < negW)
                    negW = temp.x - w;
            }
            count++;
        }

        H = Mathf.Abs(zH) + 15f * Settings.globalScale; // add the height of the lowestWP;
        hDet = true;

        LC.LoadLinkagesFromAST(null);

        Explode(origExp, false, false, null);

        return H;

    }

    bool Collision(Monad mon1, Monad mon2) {
        // checks bounds overlap;
        if (mon1.boundingBox)
            if (mon1.boundingBox.gameObject.activeInHierarchy) {
                BoundingBox bb1 = (BoundingBox)mon1.boundingBox.GetComponent<BoundingBox>();
                if (mon2.boundingBox)
                    if (mon2.boundingBox.gameObject.activeInHierarchy) {
                        BoundingBox bb2 = (BoundingBox)mon2.boundingBox.GetComponent<BoundingBox>();
                        if (bb1.Collides(bb2))
                            return true;
                    }
            }

        return false;
    }

    // Side Conduit Functions;
    public void UpdateTipGroup(Waypoint escWP) {
        escWP.myTipGroup.transform.position = escWP.transform.position;
        foreach (Transform child in escWP.myTipGroup.transform)
            if (child.GetComponent<Waypoint>()) {
                Waypoint childWP = child.GetComponent<Waypoint>();
                foreach (Link refL in childWP.refLinks)
                    if (refL.gameObject.activeInHierarchy)
                        refL.UpdateLink(true);
            }

    }

    public Waypoint FindTipWP(IOGC receiver, bool right) {
        if (right) {
            foreach (Waypoint wp in escTipWPsR)
                if (wp.myReceiver == receiver)
                    return wp;

            if (receiver == recWPsR[0].myReceiver)
                return recWPsR[0];
        }
        else
            foreach (Waypoint wp in escTipWPsL)
                if (wp.myReceiver == receiver)
                    return wp;

        return null;
    }

    public void AddToEscRoute(Waypoint passWP, LinkGroup passLG, List<Waypoint> tList) {
        // insert one below tip and then get sorted into place;
        tList.Insert(1, passWP);
        passWP.myEscLink.To = tList[0];

        if (tList.Count > 2) {
            StraightLink nextLink = tList[2].myEscLink;
            nextLink.To = passWP;
            if (nextLink.gameObject.activeInHierarchy)
                nextLink.UpdateLink(false);
            // copy LGs up;
            //     foreach (LinkGroup lG in nextLink.myLGs)
            //      lG.InsertLink(passWP.myEscLink, lG.links.IndexOf(nextLink) + 1, true, true);
        }

        SortLinkList(tList);
    }

    public void SortAllLists() {
        SortLinkList(recWPsR);
        foreach (List<Waypoint> tList in escWPsR)
            SortLinkList(tList);

        SortLinkList(recWPsL);
        foreach (List<Waypoint> tList in escWPsL)
            SortLinkList(tList);
    }

    void SortLinkList(List<Waypoint> tList) {
        // bubble sort waypoint list;
        Waypoint wp1;
        Waypoint wp2;

        float z1;
        float z2;

        for (int ii = 1; ii < tList.Count - 1; ii++) {
            wp1 = tList[ii];
            wp2 = tList[ii + 1];
            z1 = transform.InverseTransformPoint(wp1.transform.position).z;
            z2 = transform.InverseTransformPoint(wp2.transform.position).z;

            if ((wp1.escUp && z1 < z2) || (!wp1.escUp && z1 > z2)) {
                tList[ii] = wp2;
                tList[ii + 1] = wp1;

                // remove down;
                foreach (LinkGroup lG in wp1.myEscLink.myLGs)
                    if (lG.links.Contains(wp2.myEscLink))
                        lG.RemoveLink(wp2.myEscLink);

                // copy LGs up;
                foreach (LinkGroup lG in wp1.myEscLink.myLGs)
                    lG.InsertLink(wp2.myEscLink, lG.links.IndexOf(wp1.myEscLink) + 1, true, true);

                if (wp2.parent.GetComponent<CallGC>().myEscLG.links.Contains(wp1.myEscLink))
                    wp2.parent.GetComponent<CallGC>().myEscLG.RemoveLink(wp1.myEscLink);

                wp2.myEscLink.To = wp1.myEscLink.To;
                wp1.myEscLink.To = wp2;

                if (wp1.myEscLink.gameObject.activeInHierarchy)
                    wp1.myEscLink.UpdateLink(false);

                if (wp2.myEscLink.gameObject.activeInHierarchy)
                    wp2.myEscLink.UpdateLink(false);

                if (ii > 1)
                    ii -= 2;
            }

        }

        if (tList.Count > 1)
            tList[1].myEscLink.To = tList[0];

    }

    public Waypoint NewTip(bool escUp, IOGC receiver, bool right) {
        // create tip escapeWP and add to membrane / assign values;
        Waypoint newTip = Items.NewWaypoint(false, "EscapeTip_" + name.ToString(), false);
        newTip.escUp = escUp;
        newTip.myReceiver = receiver;

        // create list of waypoints for tip and add to left or right list<list<WP>> / set selfInd of tip to current list<list<WP>> count;
        List<Waypoint> newList = new List<Waypoint>();
        if (right) {
            escTipWPsR.Add(newTip);
            escWPsR.Add(newList);
            newTip.selfInd = escWPsR.Count;
        }
        else {
            escTipWPsL.Add(newTip);
            escWPsL.Add(newList);
            newTip.selfInd = escWPsL.Count;
        }
        allTipWP.Add(newTip);

        // create link and references to escape route (up and out or down and in);
        Transform contTrans;
        if (escUp && right)
            contTrans = urWPCont.transform;
        else if (escUp && !right)
            contTrans = ulWPCont.transform;
        else if (!escUp && right)
            contTrans = lrWPCont.transform;
        else
            contTrans = llWPCont.transform;

        StraightLink tipLink = AssignTipToContainer(contTrans, newTip, right);
        newTip.myEscLink = tipLink;
        newList.Add(newTip);
        newTip.parentList = newList;
        newTip.transform.localPosition = new Vector3((float)newTip.selfInd * 1f * Settings.globalScale, 0f, 0f);
        tipLink.Show(false, false);

        return newTip;

    }

    StraightLink AssignTipToContainer(Transform contTrans, Waypoint newTip, bool right) {
        // connect new tip WP to WP container / set external/internal index to sum of other external/internal wps;
        StraightLink tipLink = Items.NewStraightLink(newTip, newTip.escUp ? routingWPs[1] : routingWPs[3], contTrans);
        newTip.transform.SetParent(contTrans, false);

        int ind = 0;
        foreach (Waypoint wp in right ? escTipWPsR : escTipWPsL)
            if ((wp.escUp && newTip.escUp) || (!wp.escUp && !newTip.escUp))
                ind++;

        if (newTip.escUp)
            newTip.extInd = ind;
        else
            newTip.intInd = ind;

        return tipLink;

    }

    void Flipper(float lerp) {
        int count = 1;
        if (!open)
            count = 0;
        float spc = 1f * Settings.globalScale;
        float drop = -2f * Settings.globalScale;

        if (open) {
            // spread open tip WPs;
            foreach (Waypoint wp in escTipWPsL) {
                wp.MoveTo(Vector3.Lerp(wp.transform.localPosition, new Vector3(-count * spc, 0f, wp.escUp ? drop : -drop), lerp));
                count++;
            }

            count = 1;
            foreach (Waypoint wp in escTipWPsR) {
                wp.MoveTo(Vector3.Lerp(wp.transform.localPosition, wp.escUp ? new Vector3(count * spc, 0f, drop) : new Vector3(-count * spc, 0f, -drop), lerp));
                count++;
            }
        }
        else {
            // collapse tip WPs;
            foreach (Waypoint wp in allTipWP)
                if (!wp.escUp) {
                    wp.MoveTo(Vector3.Lerp(wp.transform.localPosition, new Vector3(-count * spc, 0f, -drop * 2f), lerp));
                    count++;
                }

            count = 1;
            foreach (Waypoint wp in allTipWP)
                if (wp.escUp) {
                    wp.MoveTo(Vector3.Lerp(wp.transform.localPosition, new Vector3(count * spc, 0f, drop), lerp));
                    count++;
                }
        }
    }

}