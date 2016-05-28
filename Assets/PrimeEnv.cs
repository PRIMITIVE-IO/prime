using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine.VR;

/* PRIME;
 * Collaborative Graphical Programming;
 * (c) 2015-2016;
 * CEO/Founder: John Voorhees;
 * Software Engineer: Liam Fox;
 * Software Consultant: Aidan Musnitsky;
 */

public class PrimeEnv : MonoBehaviour {
    // the AST;
    public ProgramSC program;
    public GameObject primitiveContainer;

    // Persistent Objects;
    public CodeEditor CE; // prefab;
    public PrimeMenu MM; // prefab;
    public GameObject CameraRig; // prefab;

    // Shaders and Materials Declared in Unity;
    public Shader mainShader, transShader;
    public Material mainFontMat;

    // Camera Vars;
    public Camera cam;  // declared in Unity;
    CameraClickAndDrag ccD;
    public Camera viveCam; // prefab;

    // Selection Vars;
    public ObjectGC selectedObjectGC;
    public ExprListGC selectedFunction;
    public Vector selectedVec;
    public Waypoint selectedWP;
    Ray ray;
    RaycastHit hit;
    public IOGC hovTarget;

    // input;
    int accumulator = 0;

    // INIT Functions;
    void Awake() {
        // primitives;
        primitiveContainer = new GameObject();
        primitiveContainer.name = "Primitives";
        Settings.InitMaterials(this);
        Shapes.InitShapes(this);
        Shapes.InitBacks(this);

        // select 2D cam or Vive Cam depending on presence of Vive;
        cam.gameObject.SetActive(!Settings.VIVE);
        MM.GetComponent<Canvas>().worldCamera = cam;
        CameraRig.SetActive(Settings.VIVE);
        cam.orthographic = !Settings.vrMode;
        MM.GetComponent<Canvas>().planeDistance = .5f;

        if (Settings.VIVE)
            cam = viveCam;

        // initialize Theme and speed settings;
        Time.timeScale = 1f;
        Settings.SetTheme("TRON", cam);

        // load default program;
        program = LoadProgram("Program_RSA.txt");
        program.pgc.InitGC();
        program.pgc.BuildProgram();
        program.pgc.Explode(false, null);

        if (!Settings.vrMode) {
            // camera 2D mode;
            ccD = cam.gameObject.GetComponent<CameraClickAndDrag>();
            ccD.SetOverheadPos();
            ccD.StartCoroutine(ccD.ZoomTo(gameObject, 0));
        }

    }

    // ACTION Functions;
    public ProgramSC LoadProgram(string passProg) {
        // Parse grammar and create program -> create layout from AST;        
        ProgramSC loadProg = new Parser(passProg, true).GetProgram();
        loadProg.transform.SetParent(transform, false);
        loadProg.primeEnv = this;
        return loadProg;
    }

    public IOGC HoverHighlight(GameObject target) {
        if (program.executing)
            return null;

        if (hovTarget) {
            if (GetFunct(target) != hovTarget) {
                // deselect other target;
                int resetState = 1;
                if (hovTarget.parentFDGC.inactive)
                    resetState = 3;
                hovTarget.parentFDGC.Highlight(resetState);
                hovTarget = null;
                return HoverHighlight(target);
            }

            // target has not left curr target;
            return hovTarget;
        }

        ExprListGC tempFunct = GetFunct(target);
        if (tempFunct.GetComponent<IOGC>()) {
            hovTarget = (IOGC)tempFunct;
            hovTarget.parentFDGC.Highlight(2);
        }
        return hovTarget;

    }

    public void Deselect() {
        if (selectedObjectGC) {
            selectedObjectGC.SetState(1, 0);
            selectedObjectGC = null;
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

    // FIND Functions;
    ExprListGC GetFunct(GameObject target) {
        switch (target.tag) {
            case "IO":
                return target.GetComponent<IOGC>();
            case "EXPRLIST":
                return target.GetComponent<ExprListGC>();
            case "LINK":
                return null;
            case "PRIMEENV":
                return null;
            default:
                return GetFunct(target.transform.parent.gameObject); // get next object up;                
        }
    }

    void SelectUp(GameObject target) {
        // find parent that is a primary type (Funct/Obj/Data etc) and select it;
        switch (target.tag) {
            case "FUNCT":
                selectedFunction = target.transform.GetComponent<ExprListGC>();
                if (selectedFunction.ioFunct.parentFDGC.name == "main") {
                    CE.Close();
                    if (program.pgc.exp)
                        program.StartCoroutine(program.Executor());
                    else {
                        Animation newAnim = new Animation();
                        program.pgc.Explode(true, newAnim);
                        StartCoroutine(newAnim.Animate(0, Settings.countDown));
                    }
                    return;
                }
                selectedFunction.Select(true);

                StartCoroutine(ccD.ZoomTo(selectedFunction.ioFunct.parentFDGC.gameObject, Settings.camCD));
                break;
            case "OBJECT":
                selectedObjectGC = target.transform.GetComponent<ObjectGC>();
                selectedObjectGC.SetState(2, Settings.countDown);
                ccD.StartCoroutine(ccD.ZoomTo(selectedObjectGC.gameObject, Settings.camCD));
                break;
            case "DATA":
                selectedVec = target.transform.GetComponent<Vector>();
                selectedVec.Select(true);
                ccD.StartCoroutine(ccD.ZoomTo(target, Settings.camCD));
                break;
            case "WAYPOINT":
                selectedWP = target.GetComponent<Waypoint>();
                break;
            case "PRIMEENV":
                return;
            default:
                SelectUp(target.transform.parent.gameObject);
                break;
        }
    }

    SemanticController FindUp(GameObject original) {
        switch (original.tag) {
            case "PRIMEENV":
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

    // INPUT Functions;     
    public void InputHandler(int passInput) {
        // Menu toggle;
        if (passInput == 2 && !Settings.gear) {
            if (!program.executing && program.ExecutionStack.Count > 0) {
                program.pgc.ClearInstances(false);
                foreach (Breadcrumbs bC in program.ExecutionStack)
                    Destroy(bC.Clock);
                program.ExecutionStack.Clear();
            }
            else if (!Settings.VIVE)
                MM.Show(!MM.shown);
            /*
            else {
                if (program.pgc.objStack[0].exp == 2)
                    program.pgc.objStack[0].AllCollapse(false, null);
                else
                    program.pgc.objStack[0].AllExplode(2, null);
            }
            */
        }

        // In-engine;
        if (!MM.shown || !Settings.vrMode || Settings.VIVE) {
            if (!program.executing) {
                // SELECT: if mouse is down -> select;        
                if (passInput == 0) {
                    // deselect;
                    Deselect();
                    if (Physics.Raycast(ray, out hit, Mathf.Infinity)) {
                        if (hit.transform.tag == "BOUNDINGBOX")
                            SelectUp(hit.transform.gameObject); // get parent function/obj/data -> select;
                    }
                    else if (!Settings.vrMode)
                        StartCoroutine(ccD.ZoomTo(gameObject, Settings.camCD));  // reset view to overhead;
                    else if (Settings.VIVE && program.pgc.exp) {
                        /*
                        OBJGroup objG = program.pgc.objStack[0];
                        program.pgc.objStack.RemoveAt(0);
                        program.pgc.objStack.Insert(program.pgc.objStack.Count, objG);
                        program.pgc.Explode(true, null);
                        */
                    }
                }

                // CODE Box;
                if (passInput == 1)
                    if (Physics.Raycast(ray, out hit, Mathf.Infinity))
                        CE.Open(FindUp(hit.transform.gameObject));
                    else
                        CE.Close();

                /*
                if (passInput == 3)
                    // Explode/Collapse;
                    if (!program.pgc.objStack[0].AllCollapsed())
                        program.pgc.objStack[0].AllCollapse(true, null);
                    else
                        program.pgc.objStack[0].AllExplode(1, null);
                        */
            }
            else {
                // Time controls;              
                if (!Settings.paused) {
                    if (passInput < 2)
                        foreach (Breadcrumbs bC in program.ExecutionStack) {
                            if (passInput == 0) {
                                /*
                                bC.crumb -= System.Convert.ToInt32(.05f * (float)bC.Count);
                                if (bC.crumb < 0)
                                    bC.crumb = 0;
                                    */
                            }

                            if (passInput == 1) {
                                MM.FadeOut(MM.FF);
                                program.pgc.ClearInstances(true);

                                // Set future jump point;
                                bC.jumpPoint = bC.crumb + System.Convert.ToInt32(.05f * (float)bC.Count);
                                if (bC.jumpPoint > bC.Count - 2)
                                    bC.jumpPoint = bC.Count - 2;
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
        if (Settings.VIVE)
            return;

        if (CE.gameObject.activeInHierarchy)
            if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.PageDown))
                CE.Close();
            else
                return;

        // MOUSE ..............
        // HIGHLIGHT: create ray from mouse point and test if it intersects with object;
        ray = cam.ScreenPointToRay(Input.mousePosition);

        if (Physics.Raycast(ray, out hit, Mathf.Infinity)) {
            if (hit.transform.tag == "BOUNDINGBOX")
                HoverHighlight(hit.transform.gameObject); // highlight target;
        }
        else {
            if (hovTarget) {
                // ray has passed out of hov Target -> de-highlight;                
                int resetState = 1;
                if (hovTarget.parentFDGC.inactive)
                    resetState = 3;
                hovTarget.parentFDGC.Highlight(resetState);
                hovTarget = null;
            }
        }

        // Input Handler Mapping;
        if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.PageUp) || Input.GetKeyDown(KeyCode.LeftArrow))
            InputHandler(0); // "Left Click";
        if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.PageDown) || Input.GetKeyDown(KeyCode.RightArrow))
            InputHandler(1); // "Right Click";
        if (Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.Period) || Input.GetKeyDown(KeyCode.F1) || Input.GetKeyDown(KeyCode.UpArrow))
            InputHandler(2); // "Up Arrow";
        if (Input.GetKeyDown(KeyCode.F5) || Input.GetKeyDown(KeyCode.DownArrow))
            InputHandler(3); // "Down Arrow";

        // KEYBOARD............
        if (Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Return))
            if (program.pgc.exp || !Settings.VIVE)
                program.StartCoroutine(program.Executor());
            else {
                program.pgc.Explode(true, null);
            }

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

}
