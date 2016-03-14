using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/* FUNCTION CONTAINER is a container for sets of Functions;
 * Total height and position of IO function is controlled. 
 * Organizes functions in patterend arrangement;
 * Cloned fC's are stacked on one another to simulate call stacks in functional or OOP;
 */

public class FunctCont : GraphicalController {

    // Persistent Objects;
    public List<Monad> monadList = new List<Monad>(); // all computable monads in fC (no data);
    List<List<Monad>> bracketList = new List<List<Monad>>(); // levels of dependence;
    public List<CallFunct> callList = new List<CallFunct>();
    public List<CircleLink> bridgeLinks = new List<CircleLink>();
    public Waypoint[] routingWPs = new Waypoint[6];
    GameObject urWPCont;
    GameObject ulWPCont;
    GameObject lrWPCont;
    GameObject llWPCont;

    // Escape channel waypoint lists;
    public List<List<Waypoint>> escWPsR = new List<List<Waypoint>>(); // Call.routingWP[1] on RHS;
    public List<List<Waypoint>> escWPsL = new List<List<Waypoint>>(); // Call.routingWP[1] on LHS;
    public List<Waypoint> escTipWPsR = new List<Waypoint>(); // tip of channel before routingWP[1];
    public List<Waypoint> escTipWPsL = new List<Waypoint>(); // tip of channel before routingWP[0];

    // Recursive channel waypoint lists;
    public List<Waypoint> recWPsR = new List<Waypoint>(); // Call.routingWP[1] on RHS;
    public List<Waypoint> recWPsL = new List<Waypoint>(); // Call.routingWP[1] on LHS;

    public Membrane parentMem; // if cloned -> base mem;
    public OBJ parentObj;
    public IOFunct ioFunct;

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
    void Awake() {
        urWPCont = new GameObject();
        ulWPCont = new GameObject();
        lrWPCont = new GameObject();
        llWPCont = new GameObject();

        urWPCont.transform.SetParent(transform, false);
        ulWPCont.transform.SetParent(transform, false);
        lrWPCont.transform.SetParent(transform, false);
        llWPCont.transform.SetParent(transform, false);

        // 0 - 1 Side external bypass WPs;
        routingWPs[0] = Items.NewWaypoint(false, "O-LBypass", false);
        routingWPs[1] = Items.NewWaypoint(false, "O-RBypass", false);

        routingWPs[0].rhs = false;
        routingWPs[1].rhs = true;

        routingWPs[0].myTipGroup = ulWPCont;
        routingWPs[1].myTipGroup = urWPCont;

        routingWPs[0].myEscFC = this;
        routingWPs[1].myEscFC = this;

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

        // recursive rouWPs;
        routingWPs[4] = Items.NewWaypoint(false, "O-LRecursive", false);
        routingWPs[5] = Items.NewWaypoint(false, "O-RRecursive", false);

        routingWPs[4].rhs = false;
        routingWPs[5].rhs = true;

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

    }

    void Start() {
        // activate or deactivate waypoints on start;
        if (baseFC) {
            foreach (Monad funct in monadList) {
                foreach (Waypoint way in funct.inputWPs)
                    if (way.hasHandles)
                        way.Show(true, !baseFC, false);

            }

            // hide all sub functions;
            if (inactive)
                SetState(3, 0);
            else
                SetState(1, 0);
            ShowAll(false);
        }

        foreach (Waypoint rouWP in routingWPs)
            rouWP.name = rouWP.name.ToString() + ":" + name.ToString();

    }

    public void LoadFunctFromAST(ExprSemanticController esc, List<string> paras) {
        //  Dictionary<ExprSemanticController, int> placement = new Dictionary<ExprSemanticController, int>();

        foreach (string p in paras)
            ioFunct.AddInput(p);
        LoadFunctFromASTRec(esc, 0, 0);
    }

    void LoadFunctFromASTRec(ExprSemanticController esc, int parent, int ind) {
        //should definitely start at Expr, 0,0
        if (esc is ExprListSemanticController) {
            ExprListSemanticController cast = (ExprListSemanticController)esc;
            GameObject newGO = cast.gameObject;

            if (cast.Children.Count == 0)
                return;
            else if (cast.ST.Contains(cast.symb, cast.scope)) {
                //ultimately need to add several
                //AddFunct(Items.NewFunct(loadF.name, baseFC, loadF.numInp), monadList[loadF.parentInd].inputWPs[loadF.wpInd]);
                //public void AddFunct(Function passFunct, Waypoint attachWP)

                CallFunct callF = (CallFunct)Items.NewFunct(newGO, "CALL", baseFC, cast.Children.Count - 1);
                callList.Add(callF);

                callF.name = "CALL:" + cast.scope.ToString() + "." + cast.symb.ToString();
                //   callF.label.text = callF.name;
                callF.StartCoroutine(callF.SetState(1, 0));

                monadList.Add(callF);
                callF.AttachTo(monadList[parent].inputWPs[ind]);

                // attach and wait for IOLink to establish connection;
                if (parentMem)
                    parentMem.callFuncts.Add(callF);
            }
            else {
                // create new function;
                Function newF = Items.NewFunct(newGO, cast.symb, baseFC, 0);

                newF.StartCoroutine(newF.SetState(1, 0));

                monadList.Add(newF);
                newF.AttachTo(monadList[parent].inputWPs[ind]);

            }
            int indx = monadList.Count - 1;
            if (newGO.name != "COMP") {
                if (!cast.ST.LibContains(cast.symb)) {
                    LoadFunctFromASTRec(cast.Children[0], indx, 0);
                    for (int i = 1; i < cast.Children.Count; ++i)
                        LoadFunctFromASTRec(cast.Children[i], indx, i);
                }
                else {
                    for (int i = 1; i < cast.Children.Count; ++i)
                        LoadFunctFromASTRec(cast.Children[i], indx, i - 1);
                }
            }
            else {
                // add 5 channels for Comp Function;
                LoadFunctFromASTRec(cast.Children[1], indx, 0);
                LoadFunctFromASTRec(cast.Children[2], indx, 1);
                LoadFunctFromASTRec(cast.Children[3], indx, 2);
                LoadFunctFromASTRec(cast.Children[4], indx, 4);
                LoadFunctFromASTRec(cast.Children[5], indx, 3);
            }
        }
        else if (esc is ExprVarSemanticController) {
            ExprVarSemanticController cast = esc as ExprVarSemanticController;
            if (cast.name == "varexpr2" && cast.Source.name != name) {
                // if varexpr2 links to another FC -> create CallF to that FC;
                string tempName = cast.name;
                CallFunct callF = (CallFunct)Items.NewFunct(esc.gameObject, "CALL", baseFC, 1);
                callF.name = tempName;
                //   callF.label.text = tempName;
                callList.Add(callF);
                callF.StartCoroutine(callF.SetState(1, 0));

                monadList.Add(callF);
                callF.AttachTo(monadList[parent].inputWPs[ind]);

                // attach and wait for IOLink to establish connection;
                if (parentMem)
                    parentMem.callFuncts.Add(callF);
            }
            else if (cast.name == "varexpr2" && cast.Source.name == name) {
                // link var to param in IO thru LG;
                foreach (Waypoint wp in ioFunct.inputWPs)
                    if (cast.ID == wp.name) {
                        cast.transform.SetParent(monadList[parent].inputWPs[ind].transform, false);
                        LinkIOInputToVar(wp, monadList[parent].inputWPs[ind]);
                    }
            }

        }
        else if (esc is ExprLiteralSemanticController) {
            ExprLiteralSemanticController cast = (ExprLiteralSemanticController)esc;

            DataVec newDataVec = Items.NewData(cast.gameObject, cast.Value);

            Waypoint attachWP = monadList[parent].inputWPs[ind];
            if (monadList[parent].GetComponent<Function>())
                monadList[parent].GetComponent<Function>().varList.Add(newDataVec);

            if (attachWP.childFunct)
                attachWP.childFunct.AutoDestroy();

            if (newDataVec.GetComponent<ArrayVec>()) {
                monadList.Add(newDataVec);
                newDataVec.AttachTo(attachWP);
                //dataContScript.localHomePos = Vector3.zero; // array is inside WP so no need to adjust pos;
            }
            newDataVec.transform.localPosition = attachWP.transform.localPosition;
            newDataVec.localHomePos = attachWP.transform.localPosition;
        }
        else if (esc is ExprLetSemanticController) {
            ExprLetSemanticController cast = (ExprLetSemanticController)esc;

            int i = 0;
            LoadFunctFromASTRec(cast.Expr, parent, i);
            foreach (var binding in cast.Bindings) {
                LoadFunctFromASTRec(binding.Value, monadList.Count - 1, i);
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

    // ACTION Functions;
    void SmartClone() {
        foreach (Monad mon in monadList)
            if (mon.shown && mon is Function)
                mon.GetComponent<Function>().SmartClone();
    }

    void SmartDestroy() {
        for (int i = 0; i < monadList.Count; ++i) {
            Monad m = monadList[i];
            if (m is Function)
                ((Function)m).SmartDestroy();
        }
    }

    public override IEnumerator GraphicalError() {
        yield return StartCoroutine(ioFunct.GraphicalError());
    }

    public override IEnumerator GraphicalSolve(params int[] values) {
        //if (gameObject.name != "SYSIO")
        SmartClone();
        yield return ioFunct.StartCoroutine(ioFunct.SetState(2, Settings.realCountDown));

        ioFunct.cycler = ioFunct.StartCoroutine(ioFunct.Cycle());
        //        if (Settings.ExplodeSolve)
        //          Explode(true, true, 0, false);
    }

    public override IEnumerator GraphicalReturn(params int[] values) {
        ioFunct.StartCoroutine(ioFunct.SetState(1, 0));

        //DataVec toSend = Items.NewData(((FunctionDeclSemanticController)source).result);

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

    public void AddIO() {
        // 0 - create IO Function;      
        ioFunct = (IOFunct)Items.NewFunct(new GameObject(), "IO", baseFC, 0);
        ioFunct.parentFunctCont = this;
        ioFunct.transform.parent = transform;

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

        foreach (Waypoint rouWP in routingWPs)
            rouWP.myParentIO = ioFunct;

        ioFunct.StartCoroutine(ioFunct.SetState(1, 0));
        ioFunct.StartCoroutine(ioFunct.Toggle(true, 0));

        monadList.Add(ioFunct);

    }

    public void SetState(int passState, int passCD) {
        state = passState;
        if (ioFunct.gameObject.activeInHierarchy)
            ioFunct.StartCoroutine(ioFunct.SetState(state, passCD));
    }

    void ShowAll(bool passShown) {
        foreach (Monad mon in monadList)
            if (mon.name != "IO")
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
                        }
                        testMon1.localHomePos = testMon1.returnTo.transform.InverseTransformPoint(testMon1.transform.position);
                        mon.localHomePos = mon.returnTo.transform.InverseTransformPoint(mon.transform.position);
                    }
                }
                if (reCollide)
                    ii = -1; // reset check loop;

            }

            // realign WPs;
            foreach (Monad mon in bracket)
                if (!mon.shifted) {
                    mon.returnToWP.homePos = mon.localHomePos;
                    mon.returnToWP.MoveTo(mon.returnToWP.homePos);
                }
        }
    }

    public void Select(int passState) {
        state = passState;
        SetState(state, Settings.countDown);
        int reState = state;
        if (reState == 3)
            reState = 1;

        foreach (CallFunct callF in callList) {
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
                if (!callF.receiverIO.parentFunctCont.inactive)
                    callF.receiverIO.parentFunctCont.SetState(reState, Settings.countDown);
                else if (reState == 1)
                    callF.receiverIO.parentFunctCont.SetState(3, Settings.countDown);
                else
                    callF.receiverIO.parentFunctCont.SetState(reState, Settings.countDown);
            }
        }
    }

    // EXPLODE Functions;
    public void Explode(bool passExp, bool upMem, bool passSetFanAng, Animation anim) {
        if (name == "SYSIO")
            return;

        exp = passExp;
        open = exp;
        ioFromPos = ioFunct.transform.localPosition;

        setFanAng = passSetFanAng;
        if (!setFanAng)
            parentObj.EnableColliders(false);

        if (anim != null)
            anim.lerperList.Add(Flipper);
        else
            Flipper(1f);

        if (exp) {
            if (!setFanAng)
                ShowAll(true); // show on explode;
            else
                ShowAllBounds(true);
        }
        else {
            //  foreach (CallFunct callF in callList)
            // callF.label.gameObject.SetActive(false);
        }

        // check if mem needs updating and perform update on inputs / explode stack fC's
        ioFunct.ExpandInps(passExp, anim);
        if (upMem && parentMem)
            parentMem.Explode(true, true, anim);

        if (parentMem)
            ioToPos = new Vector3(0f, 0f, parentMem.toMemR - parentMem.ioDrop);

        if (anim != null) {
            anim.lerperList.Add(Exploder);
            anim.onCompleteList.Add(ExplodeComplete);
        }
        else {
            Exploder(1f);
            ExplodeComplete();
        }

        // explode all sub functions;
        foreach (Monad mon in monadList) {
            mon.exp = passExp;
            if (anim != null)
                anim.lerperList.Add(mon.Exploder);
            else
                mon.Exploder(1f);
        }

    }

    void ExplodeComplete() {
        if (!exp) {
            if (!setFanAng)
                ShowAll(false); // hide on collapse;            
            else
                ShowAllBounds(false); // bounds have been 
        }

        if (exp) {
            // foreach (CallFunct callF in callList)
            //    callF.label.gameObject.SetActive(true);

        }

    }

    void Exploder(float lerp) {
        int count = 0;
        foreach (Monad mon in monadList) {
            if (count == 0 && parentMem)  // ioFunct;                
                mon.transform.localPosition = Vector3.Lerp(ioFromPos, ioToPos, lerp);
            else {
                // explode / collapse expressions;
                Vector3 ioRouPos = mon.transform.parent.InverseTransformPoint(ioFunct.inputWPs[0].transform.position);
                if (exp) // set to combed position;
                    mon.transform.localPosition = Vector3.Lerp(ioRouPos, mon.localHomePos, lerp);
                else // set to collapsed position;
                    mon.transform.localPosition = Vector3.Lerp(mon.localHomePos, ioRouPos, lerp);
            }
            count++;
        }
    }

    // REFERENCE Functions;
    public float GetFCH() {
        // Gets accurate H info;
        // save current exp and CD -> then fully explode;
        if (hDet)
            return H;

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

        H = Mathf.Abs(zH) + 15f * Settings.globalScale; // add the hight of the lowestWP;
        hDet = true;

        Explode(origExp, false, false, null);

        return H;

    }

    public int Score(ProgramSemanticController psc, bool externalOnly) {
        int score = 0;
        CallFunct caller;
        FunctCont receiver;

        // score with SysIO;
        foreach (var dependency in psc.MainFunction.Deps) {
            caller = dependency.Key.GetComponent<CallFunct>();
            receiver = dependency.Value.GetComponent<FunctCont>();
            if (receiver == this && caller.GetIOFunct().parentFunctCont != this)
                score++;
        }

        // score with all objects in program;
        foreach (ObjectSemanticController obj in psc.Objects)
            foreach (FunctionDeclSemanticController fsc in obj.Functions)
                foreach (var dependency in fsc.Deps) {
                    caller = dependency.Key.GetComponent<CallFunct>();
                    receiver = dependency.Value.GetComponent<FunctCont>();
                    if (receiver == this && caller.GetIOFunct().parentFunctCont != this)
                        if (!externalOnly || caller.GetIOFunct().parentFunctCont.parentObj != parentObj)
                            score++;

                }

        score += callList.Count;
        return score;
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

    public Waypoint FindTipWP(IOFunct receiver, bool right) {
        if (right) {
            foreach (Waypoint wp in escTipWPsR)
                if (wp.myReceiver == receiver)
                    return wp;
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

                if (wp2.parent.GetComponent<CallFunct>().myEscLG.links.Contains(wp1.myEscLink))
                    wp2.parent.GetComponent<CallFunct>().myEscLG.RemoveLink(wp1.myEscLink);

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

    }

    public Waypoint NewTip(bool escUp, IOFunct receiver, bool right) {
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

        StraightLink tipLink = AssignTipToContainer(contTrans, newTip, escUp, right);      
        newTip.myEscLink = tipLink;
        newList.Add(newTip);
        newTip.parentList = newList;
        newTip.transform.localPosition = new Vector3((float)newTip.selfInd * 1f * Settings.globalScale, 0f, 0f);

        return newTip;

    }

    StraightLink AssignTipToContainer(Transform contTrans, Waypoint newTip, bool escUp, bool right) {
        // connect new tip WP to WP container / set external/internal index to sum of other external/internal wps;
        StraightLink tipLink = Items.NewStraightLink(newTip, escUp ? routingWPs[1] : routingWPs[3], contTrans);
        newTip.transform.SetParent(contTrans, false);

        int ind = 0;
        foreach (Waypoint wp in right ? escTipWPsR : escTipWPsL)
            if ((wp.escUp && escUp) || (!wp.escUp && !escUp))
                ind++;

        if (escUp)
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
                if (wp.escUp)
                    wp.MoveTo(Vector3.Lerp(wp.transform.localPosition, new Vector3(-count * spc, 0f, drop), lerp));
                else
                    wp.MoveTo(Vector3.Lerp(wp.transform.localPosition, new Vector3(-count * spc, 0f, -drop), lerp));
                count++;
            }

            count = 1;
            foreach (Waypoint wp in escTipWPsR) {
                if (wp.escUp)
                    wp.MoveTo(Vector3.Lerp(wp.transform.localPosition, new Vector3(count * spc, 0f, drop), lerp));
                else
                    wp.MoveTo(Vector3.Lerp(wp.transform.localPosition, new Vector3(-count * spc, 0f, -drop), lerp));
                count++;
            }
        }
        else {
            // collapse tip WPs;
            foreach (Waypoint wp in escTipWPsL)
                if (!wp.escUp) {
                    wp.MoveTo(Vector3.Lerp(wp.transform.localPosition, new Vector3(-count * spc, 0f, -drop * 2f), lerp));
                    count++;
                }

            foreach (Waypoint wp in escTipWPsR)
                if (!wp.escUp) {
                    wp.MoveTo(Vector3.Lerp(wp.transform.localPosition, new Vector3(-count * spc, 0f, -drop * 2f), lerp));
                    count++;
                }

            count = 1;
            foreach (Waypoint wp in escTipWPsL)
                if (wp.escUp) {
                    wp.MoveTo(Vector3.Lerp(wp.transform.localPosition, new Vector3(count * spc, 0f, drop), lerp));
                    count++;
                }

            foreach (Waypoint wp in escTipWPsR)
                if (wp.escUp) {
                    wp.MoveTo(Vector3.Lerp(wp.transform.localPosition, new Vector3(count * spc, 0f, drop), lerp));
                    count++;
                }
        }
    }

}