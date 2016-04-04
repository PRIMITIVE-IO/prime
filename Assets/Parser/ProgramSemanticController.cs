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
    public TextBox label;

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
        // Set persistent vars;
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

        // load linkages;
        LC.LoadLinkagesFromAST(this);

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

        foreach (OBJ obj in objStack[0].OBJarr) {
            foreach (FunctCont fC in obj.pubMem.functCList)
                fC.Explode(fC.exp, false, false, null);
            foreach (FunctCont fC in obj.privMem.functCList)
                fC.Explode(fC.exp, false, false, null);
        }

        if (Settings.VIVE) {
            // Collapse the program;            
            Explode(false, null);
        }
        else {
            // hide all groups except first - reExp fCs to snap call esc to right position;
            objStack[0].AllExplode(2, null);        

            for (int ii = 1; ii < objStack.Count; ii++)
                objStack[ii].gameObject.SetActive(false);
        }

    }

    void SysIOFromAST(bool baseF) {
        // Create SysIO FC;
        sysIO = Items.NewFunctCont(MainFunction.gameObject, "SYSIO", true);
        sysIO.transform.SetParent(transform, false);
        sysIO.ioFunct.transform.localPosition = Vector3.zero;
        sysIO.ioFunct.returnWP.transform.localPosition = Vector3.zero;
        sysIO.LoadFunctFromAST(MainFunction.Expr, MainFunction.Parameters);
        sysIO.ioFunct.sysIOPSC = this;

        // Collapse all monads to zero;
        foreach (Monad mon in sysIO.monadList) {
            mon.localHomePos = Vector3.zero;
            mon.transform.localPosition = Vector3.zero;
            if (mon.tag == "FUNCT") {
                Function subF = (Function)mon;
                foreach (Waypoint wp in subF.routingWPs) {
                    wp.homePos = Vector3.zero;
                    wp.MoveTo(Vector3.zero);
                }
                foreach (Waypoint wp in subF.inputWPs) {
                    wp.homePos = Vector3.zero;
                    wp.MoveTo(Vector3.zero);
                }
            }
        }

        // Hide internal links;
        sysIO.ioFunct.internalLinks[0].Show(false, false);

        // Remove FC routing WPs normally used for membrane;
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

        // Sort objects into groups;
        OBJGroup newObjG;
        foreach (OBJ obj in allObjArr)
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
                    // add connected objs up to 6 total;
                    int counter = 0;
                    foreach (OBJ conObj in obj.extObjs)
                        if (!newObjG.OBJarr.Contains(conObj) && counter < 6) {
                            conObj.mounted = true;
                            conObj.transform.SetParent(newObjG.transform, false);
                            conObj.parentObjGroup = newObjG;
                            newObjG.OBJarr.Add(conObj);
                            counter++;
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


        // Initialize object groups;
        foreach (OBJGroup objG in objStack)
            objG.Init();
    }

    // ACTION Functions;
    public IEnumerator Executor() {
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
        GraphicalController gC;
        for (breadcrumbs.crumb = 0; breadcrumbs.crumb < breadcrumbs.Count; ++breadcrumbs.crumb) {
            currCrumb = breadcrumbs.crumb;
            gC = breadcrumbs.Object(currCrumb).GetComponent<GraphicalController>();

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

            if (gC && gC.isActiveAndEnabled && gC.shown && !(gC.GetComponent<Idk>()) && (currCrumb < breadcrumbs.Count - 1 || completed)) {
                // Active -> determine level of repetition and speedramp animation accordingly;
                int depth = breadcrumbs.RecursiveDepths[breadcrumbs.crumb];

                // ramped speed;
                Settings.realCountDown = System.Convert.ToInt32(breadcrumbs.AnimationTime(currCrumb));
                main.MM.SetIPS();

                if (breadcrumbs.Tag(currCrumb) == Breadcrumbs.BType.Enter) {
                    gC.tally++;
                    if (currCrumb >= breadcrumbs.jumpPoint) {
                        if (gC.tag == "LINKGROUP") {
                            if (depth < 10)
                                yield return gC.StartCoroutine(gC.GraphicalSolve(breadcrumbs.Val(currCrumb)));
                        }
                        else
                            yield return gC.StartCoroutine(gC.GraphicalSolve(breadcrumbs.Val(currCrumb)));
                    }
                }
                else if (breadcrumbs.Tag(currCrumb) == Breadcrumbs.BType.Exit) {
                    gC.tally--;
                    if (currCrumb >= breadcrumbs.jumpPoint) {
                        if (gC.tag == "FUNCT") {
                            if (gC.GetComponent<Function>().Clones.Count > 0)
                                yield return gC.StartCoroutine(gC.GraphicalReturn(breadcrumbs.Val(currCrumb)));
                        }
                        else if (gC.tag == "LINKGROUP") {
                            if (depth < 10)
                                yield return gC.StartCoroutine(gC.GraphicalReturn(breadcrumbs.Val(currCrumb)));
                        }
                        else if (gC.tag == "FUNCTCONT") {
                            if (gC.GetComponent<FunctCont>().ioFunct.Clones.Count > 0)
                                yield return gC.StartCoroutine(gC.GraphicalReturn(breadcrumbs.Val(currCrumb)));
                        }
                        else
                            yield return gC.StartCoroutine(gC.GraphicalReturn(breadcrumbs.Val(currCrumb)));
                    }
                }
            }
            else if (currCrumb == breadcrumbs.Count - 1 && !completed)
                if (gC.gameObject.activeInHierarchy)
                    gC.StartCoroutine(gC.GraphicalError()); // error at end of breadcrub trail;
                else {
                    IOFunct errIO = null;
                    if (gC.GetComponent<Function>())
                        errIO = gC.GetComponent<Function>().GetIOFunct();
                    else if (gC.GetComponent<LinkGroup>())
                        errIO = gC.GetComponent<LinkGroup>().parentIO;

                    errIO.StartCoroutine(errIO.GraphicalError());
                }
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

    public void Explode(bool passExp, Animation anim) {
        exp = passExp;

        // explode/collapse all objGroups from/to point or intermediate position;
        foreach (OBJGroup objG in objStack) {
            if (exp) {
                objG.Show(true);
                objG.AllExplode(1, anim);
            }
            else
                objG.AllExplode(0, anim);
        }

        // set open position based on current index;
        foreach (OBJGroup objG in objStack) {
            objG.openPosition = new Vector3(0f, (openPosition.y - .2f) * (float)(objStack.Count - objStack.IndexOf(objG)) / (float)objStack.Count, 0f);
            objG.closedPosition = new Vector3(0f, -(objStack.IndexOf(objG) + 1) * 5f * Settings.globalScale, 0f);
        }

        if (anim != null) {
            anim.lerperList.Add(Exploder);
            anim.onCompleteList.Add(ExplodeComplete);
        }
        else {
            Exploder(1f);
            ExplodeComplete();
        }

    }

    void ExplodeComplete() {
        // hide objGs on collapse;
        if (!exp)
            foreach (OBJGroup objG in objStack)
                objG.Show(false);
    }

    public void Exploder(float lerp) {
        // lerp between open/closed positions;
        if (exp) {
            sysIO.transform.localPosition = Vector3.Lerp(closedPosition, openPosition, lerp);
            foreach (OBJGroup objG in objStack)
                objG.transform.localPosition = Vector3.Lerp(objG.closedPosition, objG.openPosition, lerp);
        }
        else {
            sysIO.transform.localPosition = Vector3.Lerp(openPosition, closedPosition, lerp);
            foreach (OBJGroup objG in objStack)
                objG.transform.localPosition = Vector3.Lerp(objG.openPosition, objG.closedPosition, lerp);
        }

        // update center links;
        foreach (OBJGroup objG in objStack)
            objG.centerLink.UpdateLink(false);

    }

    public void ClearInstances(bool keepTally) {
        // clear out all FC instances in each Obj;
        OBJ tempObj;
        Function tempF;
        List<FunctCont> objFCs;
        for (int ii = 0; ii < objStack[0].OBJarr.Count; ii++) {
            tempObj = objStack[0].OBJarr[ii];
            objFCs = new List<FunctCont>();
            objFCs.AddRange(tempObj.pubMem.functCList);
            objFCs.AddRange(tempObj.privMem.functCList);
            foreach (FunctCont fC in objFCs)
                foreach (Monad mon in fC.monadList)
                    if (mon.shown && mon.tag == "FUNCT") {
                        tempF = mon.GetComponent<Function>();
                        tempF.StopCycle();
                        foreach (GameObject go in tempF.Clones)
                            Destroy(go);
                        tempF.Clones.Clear();
                        if (tempF.gameObject.activeInHierarchy)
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