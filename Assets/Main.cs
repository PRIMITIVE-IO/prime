using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine.VR;

/* PRIME;
 * Collaborative Graphical Programming;
 * (c) 2015;
 * CEO/Founder: John Voorhees;
 * Contributor: Liam Fox;
 */

public class Main : MonoBehaviour {
    // the AST
    ProgramSemanticController program;

    // Persistent Objects;
    public CodeEditor CE;
    public LinkController LC;
    public MainMenu MM;
    public FunctCont sysIO;
    List<OBJ> allObjArr = new List<OBJ>();
    public List<OBJ> OBJarr = new List<OBJ>(); // array of all objects;    

    // Shaders, Materials, and Fonts Declared in Unity //;
    // Shaders and Materials - diU;
    public Shader mainShaderO;
    public Shader mainShader;
    public Shader transShader;
    public Material paperMat;
    public Material shade1TMat;
    public Material mainFontMat;
    public Shader unlitShader;

    public List<Breadcrumbs> ExecutionStack = new List<Breadcrumbs>();
    List<int> crumbList = new List<int>();

    // state vars;
    bool executing = false;
    bool gear = false;

    // Camera Vars;
    public Camera cam;  // diU;
    Vector3 overheadPos;
    Vector3 vrStartPos = new Vector3(0f, .6f, 0f);
    float camY = 0f;

    // Selection Vars;
    public OBJ selectedOBJ;
    public Function selectedFunction;
    public Vector selectedVec;
    public Waypoint selectedWP;
    Ray ray;
    RaycastHit hit;
    IOFunct hovTarget;
    int accumulator = 0;
    int holdCount = 0;
    int upCount = 0;
    int downCount = 0;

    //Animation Vars;
    int fanState = 0;
    float minObjR = 60f * Settings.globalScale;
    float objRPad = 60f * Settings.globalScale;
    float bigH = 0f;

    string parseFile = "Program_RSA.txt";
    public string refName;

    // INIT Functions;
    void Awake() {
        Settings.InitMaterials(this);

        if (!Settings.vrMode) {
            cam.orthographic = true;
            MM.GetComponent<Canvas>().planeDistance = 10f;
        }
        else {
            cam.orthographic = false;
            cam.transform.eulerAngles = Vector3.zero;
            cam.transform.position = vrStartPos;
            MM.GetComponent<Canvas>().planeDistance = .5f;
        }

        // initialize Theme and speed settings;
        Time.timeScale = 2f;
        Settings.SetTheme("BLUEPRINT", cam);
        LC = GetComponent<LinkController>();
        refName = parseFile;


        // Parse grammar and create program -> create layout from AST;
        Parser p;
        if (gear)
            p = new Parser(AndroidLoader.file, false);
        else
            p = new Parser(parseFile, true);
        program = p.GetProgram(transform);
        LoadFromAST(program);

        // Create SysIO from AST;
        SysIOFromAST(program, true);

        // Zero-out all sysIO geometry;
        sysIO.transform.localPosition = Vector3.zero;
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

        // Sort all functions - eventually;
        MasterSort(program);

        // Clean up layout;
        StartCoroutine(Fan(0, 0));

        if (OBJarr.Count == 2)
            camY = 90f; // rotate camera 90 for 2 obj system so it fills screen better;

        // Run delayed actions that require objects to be initialized;
        StartCoroutine(DelayAction(program));

    }

    IEnumerator DelayAction(ProgramSemanticController psc) {
        // generate all inter-object WPs and links;
        OBJ tempObj;
        for (int ii = 0; ii < allObjArr.Count; ii++) {
            tempObj = allObjArr[ii];
            for (int jj = ii + 1; jj < allObjArr.Count; jj++)
                tempObj.pubMem.AddIntObjWPLink(allObjArr[jj], true);
        }

        // create link membranes;
        // Add to membranes;
        foreach (OBJ testObj in OBJarr)
            foreach (Waypoint wp in testObj.pubMem.intObWPs)
                testObj.pubMem.AddEscWP(wp);

        // Link all calls and IOs / fan membranes;
        // initial fan;
        foreach (OBJ obj in OBJarr)
            obj.privMem.StartCoroutine(obj.privMem.Fan(0));

        // second fan...smth is wrong because intObjCondWPs whose rotations are negative are not going to final position;
        // this causes a problem with the memSort function and then messes up linkgroup routes;
        foreach (OBJ obj in OBJarr)
            obj.privMem.StartCoroutine(obj.privMem.Fan(0));

        // load linkages;
        LC.LoadLinkagesFromAST(psc);

        // make sure that all escTipWPs have been set to closed position;
        foreach (OBJ obj in OBJarr) {
            foreach (FunctCont fC in obj.privMem.functCList)
                fC.Explode(false, false, 0, false);
            foreach (FunctCont fC in obj.pubMem.functCList)
                fC.Explode(false, false, 0, false);
        }

        // determine spacing of objects and initial position of camera;
        SetLargestObjR();
        if (!Settings.vrMode)
            StartCoroutine(ZoomTo(gameObject, 0));

        // clean up links;
        LC.UpdateAllLinks();

        yield return null;
        // hide sysIO elements;
        sysIO.ioFunct.returnWP.Show(false, false, false);
        foreach (Renderer mod in sysIO.ioFunct.sysIOmods)
            mod.enabled = false;

        // clean up links again;
        LC.UpdateAllLinks();

        // grey out unused functions;
        CallFunct caller;
        foreach (var dependency in psc.MainFunction.Deps) {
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


    }

    void LoadFromAST(ProgramSemanticController program) {
        OBJ newObj;
        foreach (var obj in program.Objects) {
            newObj = ObjFromAST(obj);
            OBJarr.Add(newObj);
            allObjArr.Add(newObj);
        }
    }

    OBJ ObjFromAST(ObjectSemanticController obj) {
        OBJ newObj = Items.NewObj(obj.gameObject, obj.ID);
        newObj.LoadFunctionsFromAST(obj.Functions);
        newObj.LoadNucleusFromAST(obj.Vals);
        return newObj;
    }

    void SysIOFromAST(ProgramSemanticController fdsc, bool baseF) {
        sysIO = Items.NewFunctCont(fdsc.MainFunction.gameObject, "SYSIO", true);
        sysIO.ioFunct.transform.localPosition = new Vector3(0f, 0f, 0f);
        sysIO.LoadFunctFromAST(fdsc.MainFunction.Expr, fdsc.MainFunction.Parameters);

        // functCont.Explode(false, true, 0, false, false);

        sysIO.transform.position = new Vector3(0f, 0f, 5f * Settings.globalScale);

        OBJ sysObj = Items.NewObj(new GameObject(), "SYSIO_obj");
        sysObj.pubMem.memR = 5f * Settings.globalScale;
        sysObj.label.gameObject.SetActive(false);
        sysObj.nucleus.gameObject.SetActive(false);
        allObjArr.Insert(0, sysObj);
        sysObj.transform.parent = transform;

        sysObj.pubMem.AddFunctCont(sysIO);
        sysObj.transform.localPosition = Vector3.zero;
    }

    void MasterSort(ProgramSemanticController psc) {
        // move pseudo-public functions to priv mem;
        /*
        bool switchMem;
        FunctCont fC;
        foreach (OBJ testObj in OBJarr) {
            for (int ii = 0; ii < testObj.pubMem.functCList.Count; ii++) {
                fC = testObj.pubMem.functCList[ii];
                switchMem = PseudoPublic(testObj, fC, psc);
                if (switchMem) {
                    testObj.pubMem.functCList.Remove(fC);
                    testObj.privMem.functCList.Add(fC);
                    ii--;
                }
            }
        }
        */

        // assign connectivity score;
        foreach (OBJ testObj in OBJarr) {
            foreach (FunctCont fC2 in testObj.pubMem.functCList)
                fC2.conScore += Score(fC2, psc);
            foreach (FunctCont fC2 in testObj.privMem.functCList)
                fC2.conScore += Score(fC2, psc);
        }

        List<FunctCont> masterList;
        foreach (OBJ testObj in OBJarr) {
            masterList = new List<FunctCont>();
            foreach (FunctCont fC3 in testObj.pubMem.functCList)
                masterList.Add(fC3);
            BubbleSort(ref masterList);

            // finish this;

        }

        // Add to membranes;
        foreach (OBJ testObj in OBJarr) {
            foreach (FunctCont fC2 in testObj.pubMem.functCList)
                testObj.pubMem.AddFunctCont(fC2);
            foreach (FunctCont fC2 in testObj.privMem.functCList)
                testObj.privMem.AddFunctCont(fC2);
        }

    }

    void BubbleSort(ref List<FunctCont> passList) {
        FunctCont test1;
        FunctCont test2;
        for (int ii = 0; ii < passList.Count - 1; ii++) {
            test1 = passList[ii];
            test2 = passList[ii + 1];
            if (test1.conScore < test2.conScore) {
                passList[ii] = test2;
                passList[ii + 1] = test1;
                ii = -1;
            }
        }
    }

    int Score(FunctCont fC, ProgramSemanticController psc) {
        int score = 0;
        CallFunct caller;
        FunctCont receiverIO;
        foreach (var dependency in psc.MainFunction.Deps) {
            caller = dependency.Key.GetComponent<CallFunct>();
            receiverIO = dependency.Value.GetComponent<FunctCont>();
            if (receiverIO == fC && caller.GetIOFunct().parentFunctCont != fC)
                score++;

        }

        foreach (ObjectSemanticController obj in psc.Objects)
            foreach (FunctionDeclSemanticController fsc in obj.Functions)
                foreach (var dependency in fsc.Deps) {
                    caller = dependency.Key.GetComponent<CallFunct>();
                    receiverIO = dependency.Value.GetComponent<FunctCont>();
                    if (receiverIO == fC && caller.GetIOFunct().parentFunctCont != fC)
                        score++;

                }


        score += fC.callList.Count;
        return score;
    }

    /*
    bool PseudoPublic(OBJ testObj, FunctCont fC, ProgramSemanticController psc) {
        CallFunct caller;
        FunctCont receiverIO;
        bool switchMem = true;
        foreach (var dependency in psc.MainFunction.Deps) {
            caller = dependency.Key.GetComponent<CallFunct>();
            receiverIO = dependency.Value.GetComponent<FunctCont>();
            if (receiverIO == fC) {
                switchMem = false;
                break;
            }
        }

        if (switchMem)
            foreach (ObjectSemanticController obj in psc.Objects) {
                if (!switchMem)
                    break;

                if (obj.GetComponent<OBJ>() != testObj)
                    foreach (FunctionDeclSemanticController fsc in obj.Functions) {
                        if (!switchMem)
                            break;

                        foreach (var dependency in fsc.Deps) {
                            caller = dependency.Key.GetComponent<CallFunct>();
                            receiverIO = dependency.Value.GetComponent<FunctCont>();
                            if (receiverIO == fC) {
                                switchMem = false;
                                break;
                            }
                        }
                    }
            }

        return switchMem;
    }
        */

    void RecursiveCheckActive(FunctCont passFC) {
        foreach (CallFunct callF in passFC.callList) {
            if (callF.receiverIO && callF.receiverIO.parentFunctCont.inactive) {
                callF.receiverIO.parentFunctCont.inactive = false;
                callF.receiverIO.parentFunctCont.SetState(1, 0);
                RecursiveCheckActive(callF.receiverIO.parentFunctCont);
            }
        }

    }

    // ACTION Functions;
    IEnumerator Execute() {
        // AllCollapse(true);

        Breadcrumbs breadcrumbs = new Breadcrumbs();
        ExecutionStack.Add(breadcrumbs);
        executing = true;
        if (MM.crossHair)
            MM.crossHair.SetActive(false);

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
            program.Execute(breadcrumbs);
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
                for (int ii = 0; ii < OBJarr.Count; ii++) {
                    tempObj = OBJarr[ii];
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
                Settings.realCountDown = (int)breadcrumbs.AnimationTime(currCrumb);
                if (Settings.realCountDown == 0)
                    MM.currIPS.text = "0.0";
                else
                    MM.currIPS.text = (Mathf.Round(1f / ((float)Settings.realCountDown * .002f)) * .1f).ToString();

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
                man.StartCoroutine(man.GraphicalError()); // error at end of breadcrub trail;

        }

        //not necessary to join threads
        //t.Join();
        yield return null;
        executing = false;
    }

    IEnumerator Fan(int passState, int passCD) {
        // 0 - fan all objects evenly in a circle;
        fanState = passState;

        // animate;
        for (int ii = passCD; ii > 1; ii--) {
            Fanner(1f / ii);
            yield return new WaitForFixedUpdate();
        }

        // on complete;
        Fanner(1f);
    }

    IEnumerator ZoomTo(GameObject target, int passCD) {
        if (Settings.vrMode)
            yield break; // disable zoom function;

        // animate; 
        for (int ii = passCD; ii > 1; ii--) {
            Zoomer(target, 1f / ii);
            yield return new WaitForFixedUpdate();
        }

        // on complete;
        Zoomer(target, 1f);

    }

    void HoverHighlight(GameObject target) {
        if (executing)
            return;

        if (hovTarget) {
            if (GetFunct(target) != hovTarget) {
                // deselect other target;
                int resetState = 1;
                if (hovTarget.parentFunctCont.inactive)
                    resetState = 3;
                LC.Highlight(hovTarget.parentFunctCont, resetState);
                hovTarget = null;
                HoverHighlight(target);
                return;
            }

            // target has not left curr target;
            return;
        }

        Function tempFunct = GetFunct(target);
        if (tempFunct.name == "IO") {
            hovTarget = (IOFunct)tempFunct;
            LC.Highlight(hovTarget.parentFunctCont, 2);
        }
    }

    Function GetFunct(GameObject target) {
        switch (target.tag) {
            case "FUNCT":
                return target.GetComponent<Function>();
            case "LINK":
                return null;
            case "MAIN":
                return null;
            default:
                return GetFunct(target.transform.parent.gameObject); // get next object up;                
        }
    }

    void SelectUp(GameObject target) {
        // find parent that is a primary type (Funct/Obj/Data etc) and select it;
        switch (target.tag) {
            case "FUNCT":
                selectedFunction = target.transform.GetComponent<Function>();
                if (selectedFunction.GetIOFunct().parentFunctCont.name == "SYSIO") {
                    CE.Close();
                    StartCoroutine(Execute());
                    return;
                }
                selectedFunction.Select(true);
                StartCoroutine(ZoomTo(selectedFunction.GetIOFunct().parentFunctCont.gameObject, Settings.camCD));
                break;
            case "OBJECT":
                selectedOBJ = target.transform.GetComponent<OBJ>();
                selectedOBJ.SetState(2, Settings.countDown);
                StartCoroutine(ZoomTo(selectedOBJ.gameObject, Settings.camCD));
                break;
            case "DATA":
                selectedVec = target.transform.GetComponent<Vector>();
                selectedVec.Select(true);
                StartCoroutine(ZoomTo(target, Settings.camCD));
                break;
            case "WAYPOINT":
                selectedWP = target.GetComponent<Waypoint>();
                break;
            case "MAIN":
                return;
            default:
                SelectUp(target.transform.parent.gameObject);
                break;
        }
    }

    SemanticController FindUp(GameObject original) {
        switch (original.tag) {
            case "MAIN":
                return null;
            default:
                var a = original.GetComponent<SemanticController>();
                if (a) {
                    return a;
                }
                else {
                    return FindUp(original.transform.parent.gameObject);
                }
        }
    }

    // ANIMATION Functions;
    void Fanner(float lerp) {
        switch (fanState) {
            case 0: // Space OBJs evenly in circle;
                float alpha;
                int count = 0;
                foreach (OBJ obj in OBJarr) {
                    alpha = (float)(count) / (float)(OBJarr.Count) * 360f;
                    obj.myAlpha = alpha * Mathf.PI / 180f;
                    obj.transform.rotation = Quaternion.Euler(new Vector3(0f, Mathf.Lerp(obj.transform.rotation.eulerAngles.y, alpha + 180f, lerp), 0f));
                    count++;
                }
                break;
            default:
                break;
        }
    }

    void Zoomer(GameObject zoomTarget, float lerp) {
        // every call checks for updated position of target;
        Vector3 zoomPos = new Vector3();
        Quaternion zoomQ = new Quaternion();
        float orthS = 100f * Settings.globalScale;
        switch (zoomTarget.tag) {
            case "FUNCTCONT":
                Vector3 center = Vector3.Lerp(zoomTarget.GetComponent<FunctCont>().ioFunct.transform.position, zoomTarget.transform.position, .4f);
                zoomPos = new Vector3(center.x, center.y + 100f * Settings.globalScale, center.z);
                zoomQ = Quaternion.Euler(new Vector3(90f, 0f, -zoomTarget.transform.eulerAngles.y - 90f));
                break;
            case "OBJECT":
                zoomPos = new Vector3(zoomTarget.transform.position.x, zoomTarget.transform.position.y + 200f * Settings.globalScale, zoomTarget.transform.position.z);
                zoomQ = Quaternion.Euler(new Vector3(90f, 0f, -zoomTarget.transform.eulerAngles.y));
                break;
            case "DATA":
                zoomPos = new Vector3(zoomTarget.transform.position.x, zoomTarget.transform.position.y + 50f * Settings.globalScale, zoomTarget.transform.position.z);
                zoomQ = Quaternion.Euler(new Vector3(90f, 0f, -zoomTarget.transform.eulerAngles.y));
                break;
            case "SYSIO":
                zoomPos = overheadPos;
                zoomQ = Quaternion.Euler(new Vector3(90f, 0f, 0f));
                break;
            default:
                zoomPos = overheadPos;
                zoomQ = Quaternion.Euler(new Vector3(90f, camY, 0f));
                orthS = bigH - 70f * Settings.globalScale;
                break;
        }

        cam.transform.position = Vector3.Lerp(cam.transform.position, zoomPos, lerp);
        cam.transform.rotation = Quaternion.Lerp(cam.transform.rotation, zoomQ, lerp);

        cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, orthS, lerp);
    }

    // REFERENCE Functions;
    public void SetObjR() {
        // look through all collapsed objects and determine if default min radius is priv || priv + pub;
        float testR;
        foreach (OBJ obj in OBJarr) {
            if (obj.pubMem.AllCollapsed() && obj.privMem.AllCollapsed()) {
                testR = obj.pubMem.memR + objRPad;
                if (testR > minObjR)
                    minObjR = testR;
            }
        }
    }

    public void SetLargestObjR() {
        // find Obj that is retracted the farthest out and set overhead cam to encompass;
        float largestZ = 0f;
        float smallestZ = 0f;

        foreach (OBJ obj in OBJarr) {
            if (obj.transform.position.z > largestZ)
                largestZ = obj.transform.position.z;
            if (obj.transform.position.z < smallestZ)
                smallestZ = obj.transform.position.z;
        }

        bigH = largestZ + Mathf.Abs(smallestZ);
        float aveZ = smallestZ + bigH * .5f;

        overheadPos = new Vector3(0f, Mathf.Pow(bigH, 1.01f) * 1.4f, aveZ);
    }

    public void Deselect() {
        if (selectedOBJ) {
            selectedOBJ.SetState(1, 0);
            selectedOBJ = null;
        }
        if (selectedFunction) {
            selectedFunction.Select(false);
            selectedFunction = null;
        }
        if (selectedVec) {
            // deselect var;
            selectedVec.Select(false);
            selectedVec = null;
        }
        if (selectedWP) {
            selectedWP.Select(false);
            selectedWP = null;
        }
    }

    void ClearInstances(bool keepTally) {
        // clear out all instances;
        OBJ tempObj;
        Function tempF;
        for (int ii = 0; ii < OBJarr.Count; ii++) {
            tempObj = OBJarr[ii];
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

    bool AllCollapsed() {
        bool allCollapse = true;
        foreach (OBJ obj in OBJarr) {
            if (!obj.pubMem.AllCollapsed())
                allCollapse = false;
            if (!obj.privMem.AllCollapsed())
                allCollapse = false;
        }
        return allCollapse;
    }

    void AllCollapse(bool collapse) {
        bool allCollapse = AllCollapsed();
        if (allCollapse != collapse) {
            foreach (OBJ obj in OBJarr) {
                foreach (FunctCont fC in obj.pubMem.functCList)
                    fC.Explode(!collapse, true, Settings.countDown, false);
                foreach (FunctCont fC in obj.privMem.functCList)
                    fC.Explode(!collapse, true, Settings.countDown, false);
            }
            StartCoroutine(ZoomTo(gameObject, Settings.camCD));
        }
    }

    void InputHandler(int passInput) {
        // Menu toggle;
        if (passInput == 2 && !gear) {
            if (!executing && ExecutionStack.Count > 0) {
                MM.crossHair.SetActive(true);
                ClearInstances(false);
                foreach (Breadcrumbs bC in ExecutionStack)
                    Destroy(bC.Clock);
                ExecutionStack.Clear();
            }
            else
                MM.Show(!MM.shown);

        }

        // In-engine;
        if (!MM.shown || !Settings.vrMode) {
            if (!executing) {
                // SELECT: if mouse is down -> select;        
                if (passInput == 0) {
                    // deselect;
                    Deselect();
                    if (Physics.Raycast(ray, out hit, Mathf.Infinity)) {
                        if (hit.transform.tag == "BOUNDINGBOX")
                            SelectUp(hit.transform.gameObject); // get parent function/obj/data -> select;
                    }
                    else
                        StartCoroutine(ZoomTo(gameObject, Settings.camCD));  // reset view to overhead;
                }

                // CODE Box;
                if (passInput == 1)
                    if (Physics.Raycast(ray, out hit, Mathf.Infinity))
                        CE.Open(FindUp(hit.transform.gameObject));
                    else
                        CE.Close();

                if (passInput == 3) {
                    // Explode/Collapse;
                    AllCollapse(!AllCollapsed());
                }

            }
            else {
                // Time controls;              
                if (!Settings.paused) {
                    if (passInput < 2) {
                        foreach (Breadcrumbs bC in ExecutionStack) {
                            if (passInput == 0) {
                                /*
                                bC.crumb -= System.Convert.ToInt32(.05f * (float)bC.Count);
                                if (bC.crumb < 0)
                                    bC.crumb = 0;
                                    */
                            }

                            if (passInput == 1) {
                                MM.FadeOut(MM.FF);
                                ClearInstances(true);

                                // Set future jump point;
                                bC.jumpPoint = bC.crumb + System.Convert.ToInt32(.05f * (float)bC.Count);
                                if (bC.jumpPoint > bC.Count - 2)
                                    bC.jumpPoint = bC.Count - 2;
                            }
                        }
                    }
                }
                if (passInput == 3) { //pause/unpause;
                    MM.FadeOut(MM.Pause);
                    Settings.SetPause();
                }

            }
        }
        else {
            // In Menu;

            // Change menu item down;
            if (passInput == 3)
                MM.ScrollMenuItemDown();

            // Set Theme;
            if (MM.currMenuItem == 0) {
                if (passInput == 1)
                    if (MM.shown)
                        MM.ScrollTheme(false);

                if (passInput == 0)
                    if (MM.shown)
                        MM.ScrollTheme(true);
            }

            // Speed adjustment;
            if (MM.currMenuItem == 2) {
                if (passInput == 1)
                    Time.timeScale += .2f;
                if (passInput == 0)
                    Time.timeScale -= .2f;
            }

        }


    }

    // UPDATE;
    void Update() {
        if (CE.gameObject.activeInHierarchy)
            if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.PageDown))
                CE.Close();
            else
                return;

        // MOUSE / Gaze ..............
        // HIGHLIGHT: create ray from mouse point and test if it intersects with object;
        if (Settings.vrMode)
            ray = new Ray(cam.transform.position, cam.transform.TransformDirection(Vector3.forward));
        else
            ray = cam.ScreenPointToRay(Input.mousePosition);

        if (Physics.Raycast(ray, out hit, Mathf.Infinity) && MM.crossHair.activeInHierarchy) {
            if (hit.transform.tag == "BOUNDINGBOX")
                HoverHighlight(hit.transform.gameObject); // highlight target;
        }
        else {
            if (hovTarget) {
                // ray has passed out of hov Target -> de-highlight;                
                int resetState = 1;
                if (hovTarget.parentFunctCont.inactive)
                    resetState = 3;
                LC.Highlight(hovTarget.parentFunctCont, resetState);
                hovTarget = null;
            }
        }

        if (!gear) {
            // Input Handler Mapping;
            if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.PageUp) || Input.GetKeyDown(KeyCode.LeftArrow))
                InputHandler(0); // "Left Click";
            if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.PageDown) || Input.GetKeyDown(KeyCode.RightArrow))
                InputHandler(1); // "Right Click";
            if (Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.Period) || Input.GetKeyDown(KeyCode.F1) || Input.GetKeyDown(KeyCode.UpArrow))
                InputHandler(2); // "Up Arrow"
            if (Input.GetKeyDown(KeyCode.F5) || Input.GetKeyDown(KeyCode.DownArrow))
                InputHandler(3); // "Down Arrow"

        }
        else {
            // Menu and Theme Toggle for Gear;
            if (Input.GetMouseButtonDown(0) && !MM.shown)
                InputHandler(0);

            if (Input.GetKeyDown(KeyCode.Escape))
                InputHandler(1);

            if (Input.GetMouseButton(0))
                holdCount++;
            else
                holdCount = 0;

            if (holdCount > 50) {
                if (!executing && ExecutionStack.Count > 0) {
                    MM.crossHair.SetActive(true);
                    ClearInstances(false);
                    foreach (Breadcrumbs bC in ExecutionStack)
                        Destroy(bC.Clock);
                    ExecutionStack.Clear();
                }
                else
                    MM.Show(!MM.shown);
                holdCount = 0;
                return;
            }

            if (Input.GetAxis("Mouse Y") > 0f)
                upCount++;
            else
                upCount = 0;

            if (Input.GetAxis("Mouse Y") < 0f)
                downCount++;
            else
                downCount = 0;

            if (upCount > 5) {
                if (MM.shown)
                    InputHandler(1);
                upCount = 0;
            }

            if (downCount > 5) {
                if (MM.shown)
                    InputHandler(0);
                downCount = 0;
            }

        }


        // KEYBOARD............
        if (Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Return))
            StartCoroutine(Execute());

        if (Input.GetKeyDown(KeyCode.Space))
            Settings.SetPause(); //pause/unpause;

        if (Input.GetKeyDown(KeyCode.Keypad0) || Input.GetKeyDown(KeyCode.Keypad1) || Input.GetKeyDown(KeyCode.Keypad2) || Input.GetKeyDown(KeyCode.Keypad3) || Input.GetKeyDown(KeyCode.Keypad4) || Input.GetKeyDown(KeyCode.Keypad5) || Input.GetKeyDown(KeyCode.Keypad6) || Input.GetKeyDown(KeyCode.Keypad7) || Input.GetKeyDown(KeyCode.Keypad8) || Input.GetKeyDown(KeyCode.Keypad9)) {
            int tempVal = 0;
            if (Input.GetKeyDown(KeyCode.Keypad1))
                tempVal = 1;
            else if (Input.GetKeyDown(KeyCode.Keypad2))
                tempVal = 2;
            else if (Input.GetKeyDown(KeyCode.Keypad3))
                tempVal = 3;
            else if (Input.GetKeyDown(KeyCode.Keypad4))
                tempVal = 4;
            else if (Input.GetKeyDown(KeyCode.Keypad5))
                tempVal = 5;
            else if (Input.GetKeyDown(KeyCode.Keypad6))
                tempVal = 6;
            else if (Input.GetKeyDown(KeyCode.Keypad7))
                tempVal = 7;
            else if (Input.GetKeyDown(KeyCode.Keypad8))
                tempVal = 8;
            else if (Input.GetKeyDown(KeyCode.Keypad9))
                tempVal = 9;

            if (selectedWP) {
                accumulator *= 10;
                accumulator += tempVal;
                Debug.Log(accumulator);
            }
        }

    }

    Bounds GlobalBounds() {
        Bounds global = new Bounds();
        global.center = Vector3.zero;

        GameObject[] allBounds = GameObject.FindGameObjectsWithTag("BOUNDINGBOX");
        foreach (GameObject GO in allBounds)
            global.Encapsulate(GO.GetComponent<Renderer>().bounds);

        return global;

    }

    public float GetMinObjR() {
        return minObjR;
    }

}
