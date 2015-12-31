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
    public List<FunctCont> functCStack = new List<FunctCont>(); // call stack of clone fCs;
    public List<List<CallFunct>> extCallList = new List<List<CallFunct>>(); // used to assess spacing of routes at collapsed state;
    public List<List<CallFunct>> intCallList = new List<List<CallFunct>>(); // used to assess spacing of routes at collapsed state;
    public List<CallFunct> callList = new List<CallFunct>();

    public FunctCont parentFC; // if cloned -> base fC;
    public Membrane parentMem; // if cloned -> base mem;
    public OBJ parentObj;
    public IOFunct ioFunct;

    // State vars;
    int state;
    public bool exp = false; // functionC is collapsed or exploded;
    public bool baseFC;
    float H; // height of function (z);
    bool hDet = false;
    public int conScore = 0;
    public bool inactive = true;

    // Animation vars;    
    float currLerp = 0f; // reference for LFC function;
    int currCD = 0;
    Coroutine Exploding;
    bool pauseExp;
    float pauseLerp;
    int pauseCD;

    // Calibration vars;
    float stackD = 3f;

    // INIT Functions;    
    void Start() {
        // activate or deactivate waypoints on start;
        if (baseFC) {
            parentFC = this; // set for escWP updates in membrane;
            foreach (Monad funct in monadList) {
                foreach (Waypoint way in funct.inputWPs) {
                    if (way.hasHandles)
                        way.Show(true, !baseFC, false);
                }
                if (funct.returnWP) {
                    if (funct.returnWP.hasHandles)
                        funct.returnWP.Show(true, false, funct.name == "IO");
                }
            }

            // hide all sub functions;
            if (inactive)
                SetState(3, 0);
            else
                SetState(1, 0);
            ShowAll(false);
        }
    }

    public void LoadFunctFromAST(ExprSemanticController esc, List<string> paras) {

        Dictionary<ExprSemanticController, int> placement = new Dictionary<ExprSemanticController, int>();

        foreach (string p in paras)
            ioFunct.AddInput(p);
        LoadFunctFromASTRec(esc, 0, 0);
    }

    void LoadFunctFromASTRec(ExprSemanticController esc, int parent, int ind) {
        //should definitely start at Expr, 0,0
        if (esc is ExprListSemanticController) {
            ExprListSemanticController cast = (ExprListSemanticController)esc;
            GameObject newGO = cast.gameObject;
            // if (cast.symb == "pubkey")
            //               ind =  ind;

            if (cast.Children.Count == 0)
                return;
            else if (cast.ST.Contains(cast.symb, cast.scope)) {
                //ultimately nee d to add several
                //AddFunct(Items.NewFunct(loadF.name, baseFC, loadF.numInp), monadList[loadF.parentInd].inputWPs[loadF.wpInd]);
                //public void AddFunct(Function passFunct, Waypoint attachWP)
                newGO.tag = "FUNCT";
                newGO.name = cast.scope + "." + cast.symb;

                CallFunct funct = newGO.AddComponent<CallFunct>();
                callList.Add(funct);
                funct.AddInpWPs(cast.Children.Count - 1);
                funct.baseF = baseFC;
                funct.InitContGOs();
                funct.DrawBase();
                funct.DrawMachinery();
                funct.StartCoroutine(funct.SetState(1, 0));

                monadList.Add(funct);
                funct.AttachTo(monadList[parent].inputWPs[ind]);

                // attach and wait for IOLink to establish connection;
                if (parentMem)
                    parentMem.callFuncts.Add(funct);
            }
            else {
                newGO.tag = "FUNCT";

                switch (cast.symb) {
                    case "comp":
                        newGO.name = "COMP";
                        newGO.AddComponent<CompFunct>();
                        break;
                    case "*":
                        newGO.name = "MULT";
                        newGO.AddComponent<MultFunct>();
                        break;
                    case "-":
                        newGO.name = "SUB";
                        newGO.AddComponent<SubFunct>();
                        break;
                    case "+":
                        newGO.name = "ADD";
                        newGO.AddComponent<AddFunct>();
                        break;
                    case "%":
                        newGO.name = "MOD";
                        newGO.AddComponent<ModFunct>();
                        break;
                    default:
                        throw new System.NotImplementedException();
                }
                Function newF = newGO.transform.GetComponent<Function>();

                newF.baseF = baseFC;
                newF.InitContGOs();
                newF.DrawBase();
                newF.DrawMachinery();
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
                LoadFunctFromASTRec(cast.Children[1], indx, 0);
                LoadFunctFromASTRec(cast.Children[2], indx, 4);
                LoadFunctFromASTRec(cast.Children[3], indx, 1);
                LoadFunctFromASTRec(cast.Children[4], indx, 2);
                LoadFunctFromASTRec(cast.Children[5], indx, 3);
            }
        }
        else if (esc is ExprVarSemanticController) {
            ExprVarSemanticController cast = esc as ExprVarSemanticController;
            //if (cast.Source is ValDeclSemanticController ||) {
            //esc.gameObject.name = "idk what this is";

            //CallFunct newF = esc.gameObject.AddComponent<CallFunct>();
            //newF.baseF = baseFC;

            //newF.InitContGOs();
            //newF.DrawBase();
            //newF.DrawMachinery();
            //newF.StartCoroutine(newF.SetState(1, 0));

            //monadList.Add(newF);
            //newF.AttachTo(monadList[parent].inputWPs[ind]);


            esc.gameObject.tag = "FUNCT";
            esc.gameObject.name = cast.name;

            CallFunct funct = esc.gameObject.AddComponent<CallFunct>();
            callList.Add(funct);
            funct.AddInpWPs(1);
            funct.baseF = baseFC;
            funct.InitContGOs();
            funct.DrawBase();
            funct.DrawMachinery();
            funct.StartCoroutine(funct.SetState(1, 0));

            monadList.Add(funct);
            funct.AttachTo(monadList[parent].inputWPs[ind]);

            // attach and wait for IOLink to establish connection;
            if (parentMem)
                parentMem.callFuncts.Add(funct);

            //} else {
            //    //Idk i = esc.gameObject.AddComponent<Idk>();
            //    //esc.transform.parent = monadList[parent].inputWPs[ind].transform;
            //    //i.returnWP = monadList[parent].inputWPs[ind];

            //    esc.gameObject.tag = "FUNCT";
            //    esc.gameObject.name = cast.name;

            //    CallFunct funct = esc.gameObject.AddComponent<CallFunct>();
            //    callList.Add(funct);
            //    funct.AddInpWPs(1);
            //    funct.baseF = baseFC;
            //    funct.InitContGOs();
            //    funct.DrawBase();
            //    funct.DrawMachinery();
            //    funct.StartCoroutine(funct.SetState(1, 0));

            //    monadList.Add(funct);
            //    funct.AttachTo(monadList[parent].inputWPs[ind]);

            //    // attach and wait for IOLink to establish connection;
            //    if (parentMem)
            //        parentMem.callFuncts.Add(funct);
            //}
        } else if (esc is ExprLiteralSemanticController) {
            ExprLiteralSemanticController cast = (ExprLiteralSemanticController)esc;

            GameObject dataGO = cast.gameObject;
            dataGO.tag = "DATA";
            dataGO.name = dataGO.tag + cast.Value.ToString();
            DataVec dataContScript = dataGO.AddComponent<DataVec>();
            dataContScript.SetDec(cast.Value);
            dataContScript.Toggle(false, 0);

            Waypoint attachWP = monadList[parent].inputWPs[ind];
            if (monadList[parent].GetComponent<Function>())
                monadList[parent].GetComponent<Function>().varList.Add(dataContScript);

            if (attachWP.childFunct)
                attachWP.childFunct.AutoDestroy();

            if (dataContScript.GetComponent<ArrayVec>()) {
                monadList.Add(dataContScript);
                dataContScript.AttachTo(attachWP);
                //dataContScript.localHomePos = Vector3.zero; // array is inside WP so no need to adjust pos;
            }
            dataContScript.transform.localPosition = attachWP.transform.localPosition;
            dataContScript.localHomePos = attachWP.transform.localPosition;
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

    void LinkIOInputs(Waypoint inp1, Waypoint inp2) {
        inp2.labelText.Text = inp1.labelText.Text;
    }

    // ACTION Functions;
    void SmartClone() {
        for (int i = 0; i < monadList.Count; ++i) {
            Monad m = monadList[i];
            if (m is Function)
                ((Function)m).SmartClone();
        }
    }

    void InstantSmartClone() {
        ((Function)monadList[0]).SmartClone();
    }

    void SmartDestroy() {
        for (int i = 0; i < monadList.Count; ++i) {
            Monad m = monadList[i];
            if (m is Function)
                ((Function)m).SmartDestroy();
        }
    }

    void InstantSmartDestroy() {
        ((Function)monadList[0]).SmartDestroy();
    }

    public override IEnumerator GraphicalError() {
        yield return StartCoroutine(ioFunct.GraphicalError());
    }

    public override IEnumerator GraphicalSolve(params int[] values) {
        //if (gameObject.name != "SYSIO")
        SmartClone();
        yield return ioFunct.StartCoroutine(ioFunct.SetState(2, Settings.realCountDown));

        ioFunct.StartCoroutine(ioFunct.Cycle());
        if (Settings.ExplodeSolve)
            Explode(true, true, Settings.realCountDown, false, false);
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

        if (ioFunct.Clones.Count == 1) {
            if (Settings.ExplodeSolve)
                Explode(false, true, Settings.countDown, false, false);
            yield return ioFunct.StartCoroutine(ioFunct.GraphicalReturn(null));
            ioFunct.StopAllCoroutines();
            ioFunct.StartCoroutine(ioFunct.SetState(1, 0));
        }

        yield return null;
        //yield return ioFunct.GraphicalReturn(source);

    }

    public override IEnumerator GraphicalInstantSolve() {

        InstantSmartClone();

        yield return null;
    }

    public override IEnumerator GraphicalInstantReturn() {

        InstantSmartDestroy();

        yield return null;
    }

    public FunctCont Clone1() {
        FunctCont cloneFC = Instantiate(gameObject).GetComponent<FunctCont>();
        if (!parentFC) {
            // this is base level;
            cloneFC.parentFC = this; // this is base level;
            functCStack.Add(cloneFC);
            cloneFC.transform.parent = transform;
        }
        else {
            // set to base level;
            cloneFC.parentFC = parentFC;
            parentFC.functCStack.Add(cloneFC);
            cloneFC.transform.parent = parentFC.transform;
        }

        cloneFC.parentObj = parentObj;
        cloneFC.parentMem = parentMem;
        cloneFC.transform.localPosition = Vector3.zero;
        cloneFC.transform.localRotation = Quaternion.Euler(Vector3.zero);
        cloneFC.ioFunct.transform.localPosition = ioFunct.transform.localPosition;

        // animate the stacked position of clone;
        StartCoroutine(StackExpand(Settings.countDown));

        return cloneFC;
    }

    public void AddFunct(Function passFunct, Waypoint attachWP) {
        monadList.Add(passFunct);
        passFunct.AttachTo(attachWP);

        if (passFunct.name == "CALL") // attach and wait for IOLink to establish connection;
            parentMem.callFuncts.Add((CallFunct)passFunct);

    }

    void AddVec(Vector vec, Waypoint attachWP) {
        if (attachWP.childFunct)
            attachWP.childFunct.AutoDestroy();

        if (vec.GetComponent<ArrayVec>()) {
            monadList.Add(vec);
            vec.AttachTo(attachWP);
            vec.localHomePos = Vector3.zero; // array is inside WP so no need to adjust pos;
        }

        //funct.KillLink(way); // kill the input link that data is landing on;
    }

    public void AddIO() {
        // 0 - create IO Function;      
        ioFunct = (IOFunct)Items.NewFunct("IO", baseFC, 0);
        ioFunct.parentFunctCont = this;
        ioFunct.transform.parent = transform;
        ioFunct.StartCoroutine(ioFunct.SetState(1, 0));
        ioFunct.StartCoroutine(ioFunct.Toggle(true, 0));

        monadList.Add(ioFunct);
    }

    public void SetState(int passState, int passCD) {
        state = passState;
        ioFunct.StartCoroutine(ioFunct.SetState(state, passCD));
    }

    IEnumerator StackExpand(int passCD) {
        // animate;
        for (int ii = passCD; ii > 1; ii--) {
            StackExpander((float)(passCD - ii) / passCD);
            yield return new WaitForFixedUpdate();
        }

        // on complete;
        StackExpander(1f);
    }

    void StackExpander(float lerp) {
        // stack cloned fC's at default space;
        int stackCount = 1;
        foreach (FunctCont functC in functCStack) {
            functC.transform.localPosition = Vector3.Lerp(functC.transform.localPosition, new Vector3(0f, stackCount * stackD, 0f), lerp);
            stackCount++;
        }
    }

    void ShowAll(bool passShown) {
        foreach (Monad funct in monadList)
            if (funct.name != "IO")
                funct.Show(passShown);

        foreach (FunctCont fc in functCStack)
            foreach (Function funct2 in fc.monadList)
                funct2.Show(passShown);

        ioFunct.ShowLinks(passShown);

    }

    void ShowAllBounds(bool passShown) {
        foreach (Monad funct in monadList)
            if (funct.name != "IO")
                if (funct.boundingBox)
                    funct.boundingBox.gameObject.SetActive(passShown);

        foreach (FunctCont fc in functCStack)
            foreach (Monad funct2 in fc.monadList)
                if (funct2.boundingBox)
                    funct2.boundingBox.gameObject.SetActive(passShown);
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
                                testMon1.transform.Translate(Vector3.left * 2f);
                                mon.transform.Translate(Vector3.right * 2f);
                            }
                            else {
                                testMon1.transform.Translate(Vector3.right * 2f);
                                mon.transform.Translate(Vector3.left * 2f);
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
            foreach (Monad mon in bracket) {
                mon.returnToWP.homePos = mon.localHomePos;
                mon.returnToWP.MoveTo(mon.returnToWP.homePos);
            }
        }
    }

    // EXPLODE Functions;
    public void Explode(bool passExp, bool upMem, int passCD, bool reExp, bool setFanAng) {
        if (passExp == exp && passCD > 0 || name == "SYSIO")
            return; // escape redundant explode call (unless it's instant - 0);

        exp = passExp;
        currCD = passCD;
        if (exp) {
            if (!setFanAng)
                ShowAll(true); // show on explode;
            else
                ShowAllBounds(true);
        }

        // explode all sub functions;
        if (!reExp)
            foreach (Monad funct in monadList)
                funct.Explode(passExp, passCD);
        else
            foreach (Monad funct in monadList)
                funct.ResumeExplode();

        // check if mem needs updating and perform update on inputs / explode stack fC's
        ioFunct.StartCoroutine(ioFunct.ExpandInps(passExp, passCD));
        if (upMem) {
            foreach (FunctCont fc in functCStack)
                fc.Explode(passExp, upMem, passCD, reExp, setFanAng);
            if (parentMem)
                parentMem.StartCoroutine(parentMem.Fan(passCD));
        }

        if (passCD > 0)
            Exploding = StartCoroutine(IExplode(passCD, setFanAng));
        else {
            Exploder(1f);
            if (!exp) {
                if (!setFanAng)
                    ShowAll(false); // hide on collapse;            
                else
                    ShowAllBounds(false);
            }
        }

    }

    IEnumerator IExplode(int passCD, bool setFanAng) {
        // animate;
        for (int ii = passCD; ii > 1; ii--) {
            currCD = ii;
            Exploder(1f / ii);
            yield return new WaitForFixedUpdate();
        }

        Exploding = null;

        // on complete;
        Exploder(1f);
        if (!exp) {
            if (!setFanAng)
                ShowAll(false); // hide on collapse;            
            else
                ShowAllBounds(false);
        }

    }

    void Exploder(float lerp) {
        currLerp = lerp;
        foreach (Monad funct in monadList) {
            if (funct.name != "IO") {
                if (exp) // set to combed position;
                    funct.MoveToLocal(Vector3.Lerp(funct.transform.localPosition, funct.localHomePos, lerp));
                else {
                    // set to collapsed possition;
                    Vector3 ioRouPos = ioFunct.inputWPs[0].transform.position;
                    funct.MoveToGlobal(Vector3.Lerp(funct.transform.position, new Vector3(ioRouPos.x, ioRouPos.y, ioRouPos.z), lerp));
                }
            }
        }
    }

    public void PauseExplode() {
        if (Exploding != null) {
            StopCoroutine(Exploding);
            //foreach (Function f in monadList) {
            //   f.PauseExplode();
            // }
        }
        pauseExp = exp;
        pauseCD = currCD;
        pauseLerp = currLerp;
    }

    public void ResumeExplode() {
        Explode(!pauseExp, false, 0, false, true);
        //exp = pauseExp;
        Exploder(pauseLerp);
        Explode(pauseExp, false, pauseCD, false, false);
    }

    // REFERENCE Functions;
    public float GetFCH() {
        // Gets accurate H info;
        // save current exp and CD -> then fully explode;
        if (hDet)
            return H;

        PauseExplode();
        Explode(true, false, 0, false, true);

        float zH = 0f;
        Vector3 temp;
        foreach (Monad f in monadList) {
            if (f.name != "IO") {
                temp = ioFunct.transform.InverseTransformPoint(f.transform.position);
                if (temp.z < zH)
                    zH = temp.z;
            }
        }

        // if function was mid animation -> continue animation / else fully set;
        ResumeExplode();

        H = Mathf.Abs(zH) + 15f; // add the hight of the lowestWP;
        hDet = true;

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

    public int GetBrackCallInd(CallFunct passCall) {
        if (passCall.intRnl) {
            foreach (List<CallFunct> brackCall in intCallList) {
                foreach (CallFunct callF in brackCall)
                    if (passCall == callF)
                        return intCallList.IndexOf(brackCall) - 1;
            }
        }
        else {
            foreach (List<CallFunct> brackCall in extCallList) {
                foreach (CallFunct callF in brackCall)
                    if (passCall == callF)
                        return extCallList.IndexOf(brackCall);
            }
        }
        return -2;
    }

}