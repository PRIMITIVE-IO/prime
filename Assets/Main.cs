using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine.VR;

/* PRIME;
 * Collaborative Graphical Programming;
 * (c) 2015-2016;
 * CEO/Founder: John Voorhees;
 * Contributor: Liam Fox;
 */

public class Main : MonoBehaviour {
    // the AST
    public ProgramSemanticController program;

    // Persistent Objects;
    public CodeEditor CE; // prefab;
    public MainMenu MM; // prefab;
    public GameObject CameraRig; // prefab;

    // Shaders and Materials Declared in Unity;
    public Shader mainShader, transShader;
    public Material paperMat, shade1TMat, mainFontMat;

    // Camera Vars;
    public Camera cam;  // declared in Unity;
    CameraClickAndDrag ccD;
    public Camera viveCam; // prefab;

    Vector3 vrStartPos = new Vector3(0f, .6f, 0f);

    // Selection Vars;
    public OBJ selectedOBJ;
    public Function selectedFunction;
    public Vector selectedVec;
    public Waypoint selectedWP;
    Ray ray;
    RaycastHit hit;
    public IOFunct hovTarget;

    // input;
    int accumulator = 0;
    int holdCount = 0;
    int upCount = 0;
    int downCount = 0;

    string parseFile = "Program_RSA.txt";

    // INIT Functions;
    void Awake() {
        Settings.InitMaterials(this);
        Shapes.InitShapes();

        if (!Settings.VIVE) {
            cam.gameObject.SetActive(true);
            MM.GetComponent<Canvas>().worldCamera = cam;
        }
        else
            CameraRig.SetActive(true);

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

        if (Settings.VIVE)
            cam = viveCam;

        // initialize Theme and speed settings;
        Time.timeScale = 1f;
        Settings.SetTheme("TRON", cam);

        // Parse grammar and create program -> create layout from AST;
        Parser p;
        if (Settings.gear)
            p = new Parser(AndroidLoader.file, false);
        else
            p = new Parser(parseFile, true);
        program = p.GetProgram();
        program.transform.SetParent(transform, false);
        program.Init(parseFile);

        if (!Settings.vrMode) {
            ccD = cam.gameObject.GetComponent<CameraClickAndDrag>();
            ccD.SetOverheadPos();
            ccD.StartCoroutine(ccD.ZoomTo(gameObject, 0));
        }
    }

    // ACTION Functions;
    public IOFunct HoverHighlight(GameObject target) {
        if (program.executing)
            return null;

        if (hovTarget) {
            if (GetFunct(target) != hovTarget) {
                // deselect other target;
                int resetState = 1;
                if (hovTarget.parentFunctCont.inactive)
                    resetState = 3;
                hovTarget.parentFunctCont.Highlight(resetState);
                hovTarget = null;
                return HoverHighlight(target);
            }

            // target has not left curr target;
            return hovTarget;
        }

        Function tempFunct = GetFunct(target);
        if (tempFunct.name == "IO") {
            hovTarget = (IOFunct)tempFunct;
            hovTarget.parentFunctCont.Highlight(2);
        }
        return hovTarget;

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

    // FIND Functions;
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
                    if (program.exp)
                        program.StartCoroutine(program.Executor());
                    else {
                        Animation newAnim = new Animation();
                        program.Explode(true, newAnim);
                        StartCoroutine(newAnim.Animate(0, Settings.countDown));
                    }
                    return;
                }
                selectedFunction.Select(true);

                StartCoroutine(ccD.ZoomTo(selectedFunction.GetIOFunct().parentFunctCont.gameObject, Settings.camCD));
                break;
            case "OBJECT":
                selectedOBJ = target.transform.GetComponent<OBJ>();
                selectedOBJ.SetState(2, Settings.countDown);
                ccD.StartCoroutine(ccD.ZoomTo(selectedOBJ.gameObject, Settings.camCD));
                break;
            case "DATA":
                selectedVec = target.transform.GetComponent<Vector>();
                selectedVec.Select(true);
                ccD.StartCoroutine(ccD.ZoomTo(target, Settings.camCD));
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

    // INPUT Functions;     
    void InputHandler(int passInput) {
        // Menu toggle;
        if (passInput == 2 && !Settings.gear) {
            if (!program.executing && program.ExecutionStack.Count > 0) {
                program.ClearInstances(false);
                foreach (Breadcrumbs bC in program.ExecutionStack)
                    Destroy(bC.Clock);
                program.ExecutionStack.Clear();
            }
            else if (!Settings.VIVE)
                MM.Show(!MM.shown);
            else {
                if (program.objStack[0].exp == 2)
                    program.objStack[0].AllCollapse(false, null);
                else
                    program.objStack[0].AllExplode(2, null);
            }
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
                    else if (Settings.VIVE && program.exp) {
                        OBJGroup objG = program.objStack[0];
                        program.objStack.RemoveAt(0);
                        program.objStack.Insert(program.objStack.Count, objG);
                        program.Explode(true, null);
                    }
                }

                // CODE Box;
                if (passInput == 1)
                    if (Physics.Raycast(ray, out hit, Mathf.Infinity))
                        CE.Open(FindUp(hit.transform.gameObject));
                    else
                        CE.Close();

                if (passInput == 3)
                    // Explode/Collapse;
                    if (!program.objStack[0].AllCollapsed())
                        program.objStack[0].AllCollapse(true, null);
                    else
                        program.objStack[0].AllExplode(1, null);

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
                                program.ClearInstances(true);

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
        if (Input.GetKeyDown(KeyCode.BackQuote))
            MM.ScrollTheme(true);

        if (Settings.VIVE)
            return;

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

        if (Physics.Raycast(ray, out hit, Mathf.Infinity)) {
            if (hit.transform.tag == "BOUNDINGBOX")
                HoverHighlight(hit.transform.gameObject); // highlight target;
        }
        else {
            if (hovTarget) {
                // ray has passed out of hov Target -> de-highlight;                
                int resetState = 1;
                if (hovTarget.parentFunctCont.inactive)
                    resetState = 3;
                hovTarget.parentFunctCont.Highlight(resetState);
                hovTarget = null;
            }
        }

        if (!Settings.gear) {
            // Input Handler Mapping;
            if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.PageUp) || Input.GetKeyDown(KeyCode.LeftArrow))
                InputHandler(0); // "Left Click";
            if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.PageDown) || Input.GetKeyDown(KeyCode.RightArrow))
                InputHandler(1); // "Right Click";
            if (Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.Period) || Input.GetKeyDown(KeyCode.F1) || Input.GetKeyDown(KeyCode.UpArrow))
                InputHandler(2); // "Up Arrow";
            if (Input.GetKeyDown(KeyCode.F5) || Input.GetKeyDown(KeyCode.DownArrow))
                InputHandler(3); // "Down Arrow";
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
                if (!program.executing && program.ExecutionStack.Count > 0) {
                    program.ClearInstances(false);
                    foreach (Breadcrumbs bC in program.ExecutionStack)
                        Destroy(bC.Clock);
                    program.ExecutionStack.Clear();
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
            if (program.exp || !Settings.VIVE)
                program.StartCoroutine(program.Executor());
            else {
                program.Explode(true, null);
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
