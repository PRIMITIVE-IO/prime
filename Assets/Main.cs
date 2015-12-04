using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.IO;

/* PRIME;
 * Collaborative Graphical Programming;
 * (c) 2015;
 * CEO/Founder: John Voorhees;
 * Contributor: Liam Fox;
 */

public class Main : MonoBehaviour {
    // the AST
    ProgramSemanticController program;
    public LinkController LC;

    // Persistent Objects;
    public FunctCont sysIO;
    public List<OBJ> OBJarr = new List<OBJ>(); // array of all objects;    

    // Shaders, Materials, and Fonts Declared in Unity //;
    // Shaders and Materials - diU;
    public Shader toonShaderO;
    public Shader toonShader;
    public Material paperMat;
    public Material shade1TMat;

    // Fonts - diU;
    public TypogenicFont franklinGMC;
    public Material franklinGMC_Mat;
    public TypogenicFont flynn;
    public Material flynn_Mat;
    public Material flynnO_Mat;
    public TypogenicFont dataGoth;
    public Material dataGoth_Mat;
    public Material dataGothO_Mat;
    public TypogenicFont daniel;
    public Material daniel_Mat;
    public Material daniel_MatO;

    // Camera Vars;
    public bool vrMode = false;
    public Camera cam;  // diU;
    GameObject ioGO;
    GameObject obGO;
    Vector3 overheadPos = new Vector3(0f, 260f, 40f);

    // Selection Vars;
    public OBJ selectedOBJ;
    public Function selectedFunction;
    public Vector selectedVec;
    public Waypoint selectedWP;
    Ray ray;
    RaycastHit hit;
    IOFunct hovTarget;
    int accumulator = 0;

    //Animation Vars;
    int fanState = 0;
    public float minObjR = 60f;
    float objRPad = 60f;
    float largestObjR = 0f;

    string parseFile = "Program.txt";

    // INIT Functions;
    void Awake() {
        // initialize Theme and speed settings;
        Time.timeScale = 2f;
        Settings.SetTheme("BLUE", this, cam);

        // Parse grammar and create program -> create layout from AST;
        Parser p = new Parser(parseFile);
        program = p.GetProgram(transform);
        LoadFromAST(program);

        // Create SysIO from AST;
        sysIO = SysIOFromAST(program, true);
        sysIO.transform.position = new Vector3(0f, 0f, 5f);

        // Clean up layout;
        StartCoroutine(Fan(0, 0));
        float sysAlpha = Mathf.PI * .25f;
        sysIO.transform.position = new Vector3(minObjR * Mathf.Sin(sysAlpha), 0f, minObjR * Mathf.Cos(sysAlpha));
        sysIO.transform.rotation = Quaternion.Euler(new Vector3(0f, sysAlpha * 180f / Mathf.PI - 180f, 0f));

        StartCoroutine(DelayAction(program));

    }

    IEnumerator DelayAction(ProgramSemanticController psc) {
        // Delay 1;
        yield return null;

        // LinkContainer all calls and IOs / fan membranes;
        GenerateConduitWPs();
        foreach (OBJ obj in OBJarr) {
            if (obj.privMem.functCList.Count > 0) {
                obj.privMem.StartCoroutine(obj.privMem.Fan(0));
            }
            else {
                obj.pubMem.StartCoroutine(obj.pubMem.Fan(0));
            }
        }

#warning not loading links
        //  LoadLinkagesFromAST(psc);
        LC.LoadLinkagesFromAST(psc);

        foreach (OBJ obj in OBJarr) {
            if (obj.privMem.functCList.Count > 0) {
                obj.privMem.StartCoroutine(obj.privMem.Fan(0));
            }
            else {
                obj.pubMem.StartCoroutine(obj.pubMem.Fan(0));
            }
        }

        SetLargestObjR();
        StartCoroutine(ZoomTo(gameObject, 0));

    }

    void LoadFromAST(ProgramSemanticController program) {
        foreach (var obj in program.Objects) {
            OBJarr.Add(ObjFromAST(obj));
        }
    }

    OBJ ObjFromAST(ObjectSemanticController obj) {
        OBJ newObj = obj.gameObject.AddComponent<OBJ>();
        obj.gameObject.name = obj.ID;
        obj.gameObject.tag = "OBJECT";
        newObj.LoadFunctionsFromAST(obj.Functions);
        return newObj;
    }

    FunctCont SysIOFromAST(ProgramSemanticController fdsc, bool baseF) {
        //CallFunct newSysIO = (CallFunct)Items.NewFunct("CALL", baseF, 0);
        GameObject newGO = fdsc.MainFunction.gameObject;
        newGO.tag = "FUNCTCONT";

        FunctCont functCont = newGO.AddComponent<FunctCont>();

        functCont.baseFC = true;
        functCont.AddIO();

        functCont.transform.parent = transform;
        functCont.ioFunct.transform.localPosition = new Vector3(0f, 0f, 0f);


        functCont.LoadFunctFromAST(fdsc.MainFunction.Expr, fdsc.MainFunction.Parameters);

        functCont.Explode(false, true, 0, false, false);
        newGO.name = "SYSIO";
        newGO.transform.position = new Vector3(0f, 0f, 5f);


        return functCont;
    }

    void LoadLinkagesFromAST(ProgramSemanticController psc) {
        foreach (var obj in OBJarr) {
            obj.LoadLinkagesFromAST();
        }
        //load main linkeage
        int totalInpWPs = 0;
        foreach (var dependency in psc.MainFunction.Deps) {
            totalInpWPs += dependency.Value.GetComponent<FunctCont>().ioFunct.inputWPs.Count - 1;
        }

        foreach (var dependency in psc.MainFunction.Deps) {
            CallFunct caller = dependency.Key.GetComponent<CallFunct>();

            if (caller != null)
                caller.LinkABbyClass(dependency.Value.GetComponent<FunctCont>());
        }

    }
    
    // ACTION Functions;
    IEnumerator Execute() {
        List<KeyValuePair<SemanticController, int>> breadcrumbs = new List<KeyValuePair<SemanticController, int>>();
        program.Execute(breadcrumbs);

        //StartCoroutine(sysIO.Execute(null));

        GraphicalController prev = null;
        foreach (var crumb in breadcrumbs) {
            GraphicalController man = crumb.Key.GetComponent<GraphicalController>();

            if (man != null) {
                switch (crumb.Value) {
                    case 0:
                        yield return man.StartCoroutine(man.GraphicalSolve(crumb.Key));
                        break;
                    case 1:
                        yield return man.StartCoroutine(man.GraphicalReturn(crumb.Key));
                        break;
                    default:
                        break;
                }
            }

            prev = man;
        }

        //for (int i = breadcrumbs.Count - 1; i >= 0; --i)
        //{
        //    GraphicalController man = breadcrumbs[i].GetComponent<GraphicalController>();
        //    if (man != null)
        //    {
        //        yield return man.StartCoroutine(man.GraphicalReturn(breadcrumbs[i]));
        //    }
        //}

        yield return null;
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
        if (vrMode == true) {
            //return; // disable zoom function;
        }
        if (target.tag == "FUNCTCONT") {
            FunctCont functCont = target.transform.GetComponent<FunctCont>();
            ioGO = functCont.ioFunct.gameObject;  // temp GO to get local to world location of center;
            obGO = functCont.parentObj.gameObject;
        }

        // animate; 
        for (int ii = passCD; ii > 1; ii--) {
            Zoomer(target, 1f / ii);
            yield return new WaitForFixedUpdate();
        }

        // on complete;
        Zoomer(target, 1f);
        if (ioGO) {
            ioGO = null;
            obGO = null;
        }
    }

    void HoverHighlight(GameObject target) {
        if (hovTarget) {
            if (target == hovTarget.gameObject) {
                return; // mouse has not left current target;
            }
        }
        switch (target.tag) {
            case "FUNCT":
                Function tempFunct = target.transform.GetComponent<Function>();
                if (tempFunct.name == "IO") {
                    hovTarget = (IOFunct)tempFunct;

                    StartCoroutine(LC.Highlight(hovTarget.parentFunctCont, 2));

                    // activate hovTarget and find all Call functions -> activate subsequent IOs;
                    //HighlightIOs(hovTarget, 2);
                }
                break;
            case "LINK":
                return;
            case "MAIN":
                return;
            default:
                HoverHighlight(target.transform.parent.gameObject); // get next object up;
                break;
        }
    }

    void SelectUp(GameObject target) {
        // find parent that is a primary type (Funct/Obj/Data etc) and select it;
        switch (target.tag) {
            case "FUNCT":
                selectedFunction = target.transform.GetComponent<Function>();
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

    // ANIMATION Functions;
    void Fanner(float lerp) {
        switch (fanState) {
            case 0: // Space OBJs evenly in circle;
                int count = 0;
                float alpha;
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
        float orthS = 100f;
        switch (zoomTarget.tag) {
            case "FUNCTCONT":
                Vector3 center = Vector3.Lerp(ioGO.transform.position, obGO.transform.position, .4f);
                zoomPos = new Vector3(center.x, center.y + 100f, center.z);
                zoomQ = Quaternion.Euler(new Vector3(90f, 0f, -zoomTarget.transform.eulerAngles.y - 90f));
                break;
            case "OBJECT":
                zoomPos = new Vector3(zoomTarget.transform.position.x, zoomTarget.transform.position.y + 200f, zoomTarget.transform.position.z);
                zoomQ = Quaternion.Euler(new Vector3(90f, 0f, -zoomTarget.transform.eulerAngles.y));
                break;
            case "DATA":
                zoomPos = new Vector3(zoomTarget.transform.position.x, zoomTarget.transform.position.y + 50f, zoomTarget.transform.position.z);
                zoomQ = Quaternion.Euler(new Vector3(90f, 0f, -zoomTarget.transform.eulerAngles.y));
                break;
            case "SYSIO":
                zoomPos = overheadPos;
                zoomQ = Quaternion.Euler(new Vector3(90f, 0f, 0f));
                break;
            default:
                zoomPos = overheadPos;
                zoomQ = Quaternion.Euler(new Vector3(90f, 0f, 0f));
                orthS = Scalar(largestObjR);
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
            if (obj.pubMem.AllCollapse() && obj.privMem.AllCollapse()) {
                testR = obj.pubMem.memR + objRPad;
                if (testR > minObjR) {
                    minObjR = testR;
                }
            }
        }
    }

    public void SetLargestObjR() {
        // find Obj that is retracted the farthest out and set overhead cam to encompass;
        float testR = 0f;
        float biggestR = 0f;
        foreach (OBJ obj in OBJarr) {
            testR = Vector3.Distance(Vector3.zero, obj.transform.position);
            if (testR > biggestR) {
                biggestR = testR;
            }
        }

        if (biggestR != largestObjR) {
            largestObjR = biggestR;
            overheadPos = new Vector3(0f, Mathf.Pow(largestObjR, 1.01f) * 1.4f, 40f);
        }
    }

    float Scalar(float passFl) {
        return passFl - 20f * (passFl / 160f);
    }

    void HighlightIOs(IOFunct passIO, int passState) {
        if (passIO.GetIOFunct()) {
            passIO.GetIOFunct().StartCoroutine(passIO.GetIOFunct().SetState(passState, Settings.countDown));

            CallFunct tempCall;
            foreach (Monad subF in passIO.GetIOFunct().parentFunctCont.monadList) {
                if (subF.name == "CALL") {
                    tempCall = (CallFunct)subF;
                    if (tempCall.receiver) {
                        tempCall.receiver.ioFunct.StartCoroutine(tempCall.receiver.ioFunct.SetState(passState, Settings.countDown));
                    }
                    tempCall.StartCoroutine(tempCall.SetState(passState, Settings.countDown));
                }
            }
        }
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

    void GenerateConduitWPs() {
        OBJ tempObj;
        for (int ii = 0; ii < OBJarr.Count; ii++) {
            tempObj = OBJarr[ii];
            for (int jj = ii + 1; jj < OBJarr.Count; jj++) {
                tempObj.pubMem.AddConduitWP(OBJarr[jj], true);
            }
        }
    }

    // UPDATE;
    void Update() {
        //StartCoroutine(LC.)
        // MOUSE..............
        // HIGHLIGHT: create ray from mouse point and test if it intersects with object;
        ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out hit, Mathf.Infinity)) {
            HoverHighlight(hit.transform.gameObject); // highlight target;
        }
        else {
            if (hovTarget) {
                // ray has passed out of hov Target -> de-highlight;
                //HighlightIOs(hovTarget, 1);

                StartCoroutine(LC.Highlight(hovTarget.parentFunctCont, 1));
                hovTarget = null;
            }
        }

        // SELECT: if mouse is down -> select;
        if (Input.GetMouseButtonDown(0)) {
            // deselect;
            Deselect();
            if (Physics.Raycast(ray, out hit, Mathf.Infinity)) {
                SelectUp(hit.transform.gameObject); // get parent function/obj/data -> select;
            }
            else {
                StartCoroutine(ZoomTo(gameObject, Settings.camCD));  // reset view to overhead;
            }
        }

        // KEYBOARD............
        if (Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Return)) {
            StartCoroutine(Execute());
        }

        if (Input.GetKeyDown(KeyCode.Keypad0) || Input.GetKeyDown(KeyCode.Keypad1) || Input.GetKeyDown(KeyCode.Keypad2) || Input.GetKeyDown(KeyCode.Keypad3) || Input.GetKeyDown(KeyCode.Keypad4) || Input.GetKeyDown(KeyCode.Keypad5) || Input.GetKeyDown(KeyCode.Keypad6) || Input.GetKeyDown(KeyCode.Keypad7) || Input.GetKeyDown(KeyCode.Keypad8) || Input.GetKeyDown(KeyCode.Keypad9)) {
            int tempVal = 0;
            if (Input.GetKeyDown(KeyCode.Keypad1)) {
                tempVal = 1;
            }
            else if (Input.GetKeyDown(KeyCode.Keypad2)) {
                tempVal = 2;
            }
            else if (Input.GetKeyDown(KeyCode.Keypad3)) {
                tempVal = 3;
            }
            else if (Input.GetKeyDown(KeyCode.Keypad4)) {
                tempVal = 4;
            }
            else if (Input.GetKeyDown(KeyCode.Keypad5)) {
                tempVal = 5;
            }
            else if (Input.GetKeyDown(KeyCode.Keypad6)) {
                tempVal = 6;
            }
            else if (Input.GetKeyDown(KeyCode.Keypad7)) {
                tempVal = 7;
            }
            else if (Input.GetKeyDown(KeyCode.Keypad8)) {
                tempVal = 8;
            }
            else if (Input.GetKeyDown(KeyCode.Keypad9)) {
                tempVal = 9;
            }

            if (selectedWP) {
                accumulator *= 10;
                accumulator += tempVal;
                Debug.Log(accumulator);
            }
        }

        // Speed adjustment;
        if (Input.GetKeyDown(KeyCode.RightBracket)) {
            Time.timeScale += .2f;
        }
        if (Input.GetKeyDown(KeyCode.LeftBracket)) {
            Time.timeScale -= .2f;
        }
        if (Input.GetKeyDown(KeyCode.Space)) {
            Settings.SetPause(); //pause/unpause;
        }

        if (Input.GetKeyDown(KeyCode.F7)) {
            // Explode/Collapse;
            bool allCollapse = true;
            foreach (OBJ obj in OBJarr) {
                if (!obj.pubMem.AllCollapse()) {
                    allCollapse = false;
                }
                if (!obj.privMem.AllCollapse()) {
                    allCollapse = false;
                }
            }

            foreach (OBJ obj in OBJarr) {
                foreach (FunctCont fC in obj.pubMem.functCList) {
                    fC.Explode(allCollapse, true, Settings.countDown, false, false);
                }
                foreach (FunctCont fC in obj.privMem.functCList) {
                    fC.Explode(allCollapse, true, Settings.countDown, false, false);
                }
            }

        }

    }
}
