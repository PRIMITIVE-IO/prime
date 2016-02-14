using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;
using System.Threading;

public class ProgramSemanticController : SemanticController {

    // Persistent Objects;
    public List<ObjectSemanticController> Objects = new List<ObjectSemanticController>();
    public LinkController LC;
    Main main;
    public FunctionDeclSemanticController MainFunction;
    public FunctCont sysIO;
    public Text label;

    // Stacks;
    public List<OBJGroup> objStack = new List<OBJGroup>();
    public List<OBJ> allObjArr = new List<OBJ>();
    public List<Breadcrumbs> ExecutionStack = new List<Breadcrumbs>();

    // state vars;
    public bool executing = false;
    public bool exp = false;

    public Vector3 openPosition = new Vector3(0f, Settings.chestHeight, 0f);
    public Vector3 closedPosition = Vector3.zero;

    // INIT Functions;
    public void Init(string name) {
        main = GameObject.FindGameObjectWithTag("MAIN").GetComponent<Main>();
        LC = gameObject.AddComponent<LinkController>();

        // Create ASTs;
        LoadFromAST();
        SysIOFromAST(true);

        // name program (remove ".txt");
        string progName = "";
        string temp = ".";
        char period = temp[0];
        foreach (char c in name)
            if (c != period)
                progName = progName + c.ToString();
            else
                break;

        // position label;
        label = Items.NewText(progName, true, 40, TextAnchor.MiddleLeft, true);
        label.transform.SetParent(sysIO.transform, false);
        label.transform.Rotate(Vector3.up * 90f);
        label.transform.Translate(Vector3.right * 2f * Settings.globalScale);

        // Create link from each objG to SysIO;
        foreach (OBJGroup objG in objStack)
            objG.centerLink = Items.NewStraightLink(sysIO.ioFunct.returnWP, objG.centerWP, objG.transform);

        StartCoroutine(DelayAction());
    }

    IEnumerator DelayAction() {
        yield return null;

        // load linkages;
        LC.LoadLinkagesFromAST(this);

        yield return null;
        // hide sysIO elements;
        sysIO.ioFunct.returnWP.Show(false, false, false);
        foreach (Renderer mod in sysIO.ioFunct.sysIOmods)
            mod.enabled = false;

        // grey out unused functions;
        CallFunct caller;
        foreach (var dependency in MainFunction.Deps) {
            caller = dependency.Key.GetComponent<CallFunct>();
            caller.GetIOFunct().parentFunctCont.inactive = false;
            caller.GetIOFunct().parentFunctCont.SetState(1, 0);
            caller.receiverIO.parentFunctCont.inactive = false;
            caller.receiverIO.parentFunctCont.SetState(1, 0);
            RecursiveCheckActive(caller.receiverIO.parentFunctCont);
        }

        // hide all extra "varexpr2" -> need to remove from 1st input as it is redundant....
        GameObject[] allF = GameObject.FindGameObjectsWithTag("FUNCT");
        foreach (GameObject gO in allF)
            if (gO.name == "varexpr2") {
                gO.GetComponent<Function>().varexpr2 = true;
                gO.SetActive(false);
            }

        if (Settings.VIVE)
            Explode(false, true);

    }

    void SysIOFromAST(bool baseF) {
        sysIO = Items.NewFunctCont(MainFunction.gameObject, "SYSIO", true);
        sysIO.transform.SetParent(transform, false);
        sysIO.ioFunct.transform.localPosition = Vector3.zero;
        sysIO.ioFunct.returnWP.transform.localPosition = Vector3.zero;
        sysIO.LoadFunctFromAST(MainFunction.Expr, MainFunction.Parameters);
        sysIO.ioFunct.sysIOPSC = this;

        foreach (Monad subF in sysIO.monadList) {
            subF.localHomePos = Vector3.zero;
            subF.transform.localPosition = Vector3.zero;
            if (subF.tag == "FUNCT") {
                Function subFF = (Function)subF;
                foreach (Waypoint wp in subFF.routingWPs) {
                    wp.homePos = Vector3.zero;
                    wp.MoveTo(Vector3.zero);
                }
                foreach (Waypoint wp in subFF.inputWPs) {
                    wp.homePos = Vector3.zero;
                    wp.MoveTo(Vector3.zero);
                }
            }
        }

        sysIO.ioFunct.internalLinks[0].Show(false, false);

        foreach (Waypoint rouWP in sysIO.routingWPs)
            Destroy(rouWP.gameObject);

    }

    void LoadFromAST() {
        // load all program objects into one array;
        foreach (ObjectSemanticController obj in Objects)
            allObjArr.Add(ObjFromAST(obj));

        // create obj to obj references for grouping;
        LoadObjToObjReferences();
        SortAllObjByConnectivity();

        OBJGroup newObjG;
        foreach (OBJ obj in allObjArr) {
            if (!obj.mounted) {
                // create new objG;
                newObjG = Items.NewObjGroup();
                newObjG.name = "OBJGroup" + objStack.Count.ToString();
                newObjG.transform.SetParent(transform, false);
                objStack.Add(newObjG);

                // add first obj;
                obj.mounted = true;
                obj.transform.SetParent(newObjG.transform, false);
                obj.parentObjGroup = newObjG;
                newObjG.OBJarr.Add(obj);

                if (obj.extObjs.Count > 0) {
                    foreach (OBJ conObj in obj.extObjs)
                        // add connected objs up to 6 total;
                        if (!newObjG.OBJarr.Contains(conObj)) {
                            conObj.mounted = true;
                            conObj.transform.SetParent(newObjG.transform, false);
                            conObj.parentObjGroup = newObjG;
                            newObjG.OBJarr.Add(conObj);
                        }
                }
                else {
                    // add remaining empty objects to single group;
                    OBJ tempObj;
                    for (int ii = allObjArr.IndexOf(obj) + 1; ii < allObjArr.Count; ii++) {
                        tempObj = allObjArr[ii];
                        if (!tempObj.mounted) {
                            tempObj.mounted = true;
                            tempObj.transform.SetParent(newObjG.transform, false);
                            tempObj.parentObjGroup = newObjG;
                            newObjG.OBJarr.Add(tempObj);
                        }
                    }
                }

            }
        }

        foreach (OBJGroup objG in objStack)
            objG.Init();
    }

    // ACTION Functions;
    public IEnumerator Executor() {
        // AllCollapse(true);

        Breadcrumbs breadcrumbs = new Breadcrumbs();
        ExecutionStack.Add(breadcrumbs);
        executing = true;

        //multi threading commented out because it makes prime harder to debug.
        /*
        Thread t = new Thread(() => { program.Execute(breadcrumbs); });
        t.Start();

        //#warning this is a tiny tiny bit dangerous.
        Thread.Sleep(100);
        */

        breadcrumbs.NewClock();
        breadcrumbs.Clock.transform.SetParent(transform, false);
        breadcrumbs.Clock.transform.Translate(Vector3.up * 1f * Settings.globalScale);

        float r = ((ExecutionStack.Count - 1) * 3f + 20f) * Settings.globalScale;
        breadcrumbs.tickGO.transform.GetChild(0).Translate(Vector3.forward * (r - 3f * Settings.globalScale));
        breadcrumbs.endTickGO.transform.GetChild(0).Translate(Vector3.forward * (r - 3f * Settings.globalScale));

        // Run through entire program and create breadcrumb trail;
        bool completed = true;
        try {
            Execute(breadcrumbs);
        }
        catch {
            completed = false;

            // register error at end of timeline;
            breadcrumbs.SetErrorCondition();

        }

        breadcrumbs.LoadEvents(r);
        breadcrumbs.SetClock(r, true);

        // Animate every crumb that is attached to active object / or skip;
        int currCrumb;
        GraphicalController man;
        for (breadcrumbs.crumb = 0; breadcrumbs.crumb < breadcrumbs.Count; ++breadcrumbs.crumb) {
            currCrumb = breadcrumbs.crumb;
            man = breadcrumbs.Object(currCrumb).GetComponent<GraphicalController>();

            if (currCrumb > 0 && currCrumb == breadcrumbs.jumpPoint) {
                // catch up to current state;
                OBJ tempObj;
                for (int ii = 0; ii < objStack[0].OBJarr.Count; ii++) {
                    tempObj = objStack[0].OBJarr[ii];
                    foreach (FunctCont fC in tempObj.pubMem.functCList)
                        foreach (Monad mon in fC.monadList)
                            if (mon.shown && mon.tag == "FUNCT")
                                for (int jj = 0; jj < fC.tally; jj++)
                                    mon.GetComponent<Function>().SmartClone();

                    foreach (FunctCont fC in tempObj.privMem.functCList)
                        foreach (Monad mon in fC.monadList)
                            if (mon.shown && mon.tag == "FUNCT")
                                for (int jj = 0; jj < fC.tally; jj++)
                                    mon.GetComponent<Function>().SmartClone();

                }

            }

            if (currCrumb >= breadcrumbs.jumpPoint)
                breadcrumbs.SetClock(r, false);

            if (man && man.isActiveAndEnabled && man.shown && !(man.GetComponent<Idk>()) && (currCrumb < breadcrumbs.Count - 1 || completed)) {
                // Active -> determine level of repetition and speedramp animation accordingly;
                int depth = breadcrumbs.RecursiveDepths[breadcrumbs.crumb];

                // ramped speed;
                Settings.realCountDown = System.Convert.ToInt32(breadcrumbs.AnimationTime(currCrumb));
                if (Settings.realCountDown == 0)
                    main.MM.currIPS.text = "0.0";
                else
                    main.MM.currIPS.text = (Mathf.Round(1f / ((float)Settings.realCountDown * .002f)) * .1f).ToString();

                if (breadcrumbs.Tag(currCrumb) == Breadcrumbs.BType.Enter) {
                    man.tally++;
                    if (currCrumb >= breadcrumbs.jumpPoint) {
                        if (man.tag == "LINKGROUP") {
                            if (depth < 10)
                                yield return man.StartCoroutine(man.GraphicalSolve(breadcrumbs.Val(currCrumb)));
                        }
                        else
                            yield return man.StartCoroutine(man.GraphicalSolve(breadcrumbs.Val(currCrumb)));
                    }
                }
                else if (breadcrumbs.Tag(currCrumb) == Breadcrumbs.BType.Exit) {
                    man.tally--;
                    if (currCrumb >= breadcrumbs.jumpPoint) {
                        if (man.tag == "FUNCT") {
                            if (man.GetComponent<Function>().Clones.Count > 0)
                                yield return man.StartCoroutine(man.GraphicalReturn(breadcrumbs.Val(currCrumb)));
                        }
                        else if (man.tag == "LINKGROUP") {
                            if (depth < 10)
                                yield return man.StartCoroutine(man.GraphicalReturn(breadcrumbs.Val(currCrumb)));
                        }
                        else if (man.tag == "FUNCTCONT") {
                            if (man.GetComponent<FunctCont>().ioFunct.Clones.Count > 0)
                                yield return man.StartCoroutine(man.GraphicalReturn(breadcrumbs.Val(currCrumb)));
                        }
                        else
                            yield return man.StartCoroutine(man.GraphicalReturn(breadcrumbs.Val(currCrumb)));
                    }
                }
            }
            else if (currCrumb == breadcrumbs.Count - 1 && !completed)
                if (man.gameObject.activeInHierarchy)
                    man.StartCoroutine(man.GraphicalError()); // error at end of breadcrub trail;
                else
                    man.GetComponent<Function>().GetIOFunct().StartCoroutine(man.GetComponent<Function>().GetIOFunct().GraphicalError());

        }

        //not necessary to join threads
        //t.Join();
        yield return null;
        executing = false;
    }

    void Execute(Breadcrumbs breadcrumbs) {
        int i = MainFunction.Evaluate(null, breadcrumbs, this);
        Debug.Log(i);
    }

    public delegate void Del(float lerp);



    public void Explode(bool passExp, bool animate) {
        exp = passExp;

        IEnumerator ien = ExplodeAnim();
        Coroutine co = StartCoroutine(ExplodeAnim());

        Del del = Exploder;

        // explode/collapse all objGroups from/to point or intermediate position;
        foreach (OBJGroup objG in objStack) {
            if (exp) {
                objG.Show(true);
                objG.AllExplode(1, Settings.countDown, animate);
            }
            else
                objG.AllExplode(0, Settings.countDown, animate);
        }

        // set open position based on current index;
        foreach (OBJGroup objG in objStack)
            objG.openPosition = new Vector3(0f, (openPosition.y - .2f) * (float)(objStack.Count - objStack.IndexOf(objG)) / (float)objStack.Count, 0f);

        if (animate)
            StartCoroutine(ExplodeAnim());
        else if (!exp)
            foreach (OBJGroup objG in objStack)
                objG.Show(false);

    }

    IEnumerator ExplodeAnim() {
        // animate;
        Vector3 end = openPosition;
        if (!exp)
            end = closedPosition;
        int startCD = System.Convert.ToInt32(Settings.countDown * (1f - Vector3.Distance(sysIO.transform.localPosition, end) / Vector3.Distance(closedPosition, openPosition)));
        for (int ii = startCD; ii < Settings.countDown; ii++) {
            Exploder((float)ii / (float)Settings.countDown);
            yield return null;
        }

        // on complete;
        Exploder(1f);

        // delay so that all animations may finish;
        yield return null;
        if (!exp)
            foreach (OBJGroup objG in objStack)
                objG.Show(false);
    }

    public void Exploder(float lerp) {
        if (exp) {
            sysIO.transform.localPosition = Vector3.LerpUnclamped(sysIO.transform.localPosition, openPosition, lerp);
            foreach (OBJGroup objG in objStack)
                objG.transform.localPosition = Vector3.LerpUnclamped(objG.transform.localPosition, objG.openPosition, lerp);
        }
        else {
            sysIO.transform.localPosition = Vector3.LerpUnclamped(sysIO.transform.localPosition, closedPosition, lerp);
            foreach (OBJGroup objG in objStack)
                objG.transform.localPosition = Vector3.LerpUnclamped(objG.transform.localPosition, objG.closedPosition, lerp);
        }

        foreach (OBJGroup objG in objStack)
            objG.centerLink.UpdateLink(false);

    }

    public void ClearInstances(bool keepTally) {
        // clear out all instances;
        OBJ tempObj;
        Function tempF;
        for (int ii = 0; ii < objStack[0].OBJarr.Count; ii++) {
            tempObj = objStack[0].OBJarr[ii];
            foreach (FunctCont fC in tempObj.pubMem.functCList)
                foreach (Monad mon in fC.monadList)
                    if (mon.shown && mon.tag == "FUNCT") {
                        tempF = mon.GetComponent<Function>();
                        tempF.StopCycle();
                        foreach (GameObject go in tempF.Clones)
                            Destroy(go);
                        tempF.Clones.Clear();
                        tempF.StartCoroutine(tempF.SetState(1, 0));

                        if (!keepTally)
                            mon.tally = 0;

                    }

            foreach (FunctCont fC in tempObj.privMem.functCList)
                foreach (Monad mon in fC.monadList)
                    if (mon.shown && mon.tag == "FUNCT") {
                        tempF = mon.GetComponent<Function>();
                        tempF.StopCycle();
                        foreach (GameObject go in tempF.Clones)
                            Destroy(go);
                        tempF.Clones.Clear();
                        tempF.StartCoroutine(tempF.SetState(1, 0));

                        if (!keepTally)
                            mon.tally = 0;
                    }

        }
    }

    // REFERENCE Functions;
    void LoadObjToObjReferences() {
        // traverse program and create references for each object to object connection;
        foreach (ObjectSemanticController obj in Objects)
            foreach (FunctionDeclSemanticController fsc in obj.Functions)
                foreach (var dependency in fsc.Deps)
                    if (dependency.Value is FunctionDeclSemanticController)
                        if (dependency.Key.GetComponent<CallFunct>().GetIOFunct().parentFunctCont.parentObj != dependency.Value.GetComponent<FunctCont>().parentObj)
                            dependency.Key.GetComponent<CallFunct>().GetIOFunct().parentFunctCont.parentObj.extObjs.Add(dependency.Value.GetComponent<FunctCont>().parentObj);


        // score the connectivity of each obj;
        List<OBJ> accountedObjs;
        OBJ obj1;
        foreach (ObjectSemanticController objSC in Objects) {
            accountedObjs = new List<OBJ>();
            obj1 = objSC.GetComponent<OBJ>();
            foreach (OBJ obj2 in obj1.extObjs) {
                if (!accountedObjs.Contains(obj2)) {
                    obj1.uniqueScore++;
                    accountedObjs.Add(obj2);
                }
            }
        }

    }

    void SortAllObjByConnectivity() {
        OBJ obj1;
        OBJ obj2;
        for (int ii = 0; ii < allObjArr.Count - 1; ii++) {
            obj1 = allObjArr[ii];
            obj2 = allObjArr[ii + 1];

            if (obj2.uniqueScore > obj1.uniqueScore) {
                allObjArr[ii] = obj2;
                allObjArr[ii + 1] = obj1;
                if (ii > 0)
                    ii -= 2;
            }

        }
    }

    OBJ ObjFromAST(ObjectSemanticController obj) {
        OBJ newObj = Items.NewObj(obj.gameObject, obj.ID);
        newObj.LoadFunctionsFromAST(obj.Functions, LC);
        newObj.LoadNucleusFromAST(obj.Vals);
        return newObj;
    }

    void RecursiveCheckActive(FunctCont passFC) {
        foreach (CallFunct callF in passFC.callList) {
            if (callF.receiverIO && callF.receiverIO.parentFunctCont.inactive) {
                callF.receiverIO.parentFunctCont.inactive = false;
                callF.receiverIO.parentFunctCont.SetState(1, 0);
                RecursiveCheckActive(callF.receiverIO.parentFunctCont);
            }
        }

    }

}

