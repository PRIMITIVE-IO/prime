using System;
using Function;
using Items;
using Links;
using Object;
using Parser;
using Parser.Expr;
using UI;
using UnityEngine;
using UnityEngine.InputSystem;

/* PRIME;
 * Collaborative Graphical Programming;
 * (c) 2015-2016;
 * CEO/Founder: John Voorhees;
 * Software Engineer: Liam Fox;
 * Software Consultant: Aidan Musnitsky;
 */

public class PrimeEnv : MonoBehaviour
{
    // the AST;
    public ProgramSC program;
    public GameObject primitiveContainer;

    // Persistent Objects;
    public CodeEditor CE; // prefab;
    public PrimeMenu MM; // prefab;

    // Shaders and Materials Declared in Unity;
    public Shader mainShader, transShader;
    public Material mainFontMat;
    public Material greyBlueprint;
    public Material blueBlueprint;
    public Material whiteBlueprint;
    public Material blackBlueprint;

    // Camera Vars;
    public Camera cam; // declared in Unity;
    CameraClickAndDrag ccD;

    // Selection Vars;
    public ObjectGC selectedObjectGC;
    public ExprListGC selectedFunction;
    public Vector.Vector selectedVec;
    public Waypoint selectedWP;
    Ray ray;
    RaycastHit hit;
    public IOGC hovTarget;

    // input;
    int accumulator;

    // INIT Functions;
    void Awake()
    {
        // primitives;
        primitiveContainer = new GameObject
        {
            name = "Primitives"
        };
        Settings.InitMaterials(this);
        Shapes.InitShapes(this);
        Shapes.InitBacks(this);

        // select 2D cam or Vive Cam depending on presence of Vive;
        MM.GetComponent<Canvas>().worldCamera = cam;
        cam.orthographic = !Settings.vrMode;
        MM.GetComponent<Canvas>().planeDistance = .5f;

        // initialize Theme and speed settings;
        Time.timeScale = 1f;
        Settings.SetTheme("PRIME", cam);
    }

    void Start()
    {
        // load default program;
        program = LoadProgram("Program_RSA.txt");
        program.pgc.InitGC();
        program.pgc.BuildProgram();
        program.pgc.Explode(true, null);

        if (!Settings.vrMode)
        {
            // camera 2D mode;
            ccD = cam.gameObject.GetComponent<CameraClickAndDrag>();
            ccD.SetOverheadPos();
            ccD.StartCoroutine(ccD.ZoomTo(gameObject, 0));
        }
    }

    // ACTION Functions;
    ProgramSC LoadProgram(string passProg)
    {
        // Parse grammar and create program -> create layout from AST;        
        ProgramSC loadProg = new Parser.Parser(passProg, true).GetProgram();
        loadProg.transform.SetParent(transform, false);
        loadProg.primeEnv = this;
        return loadProg;
    }

    IOGC HoverHighlight(GameObject target)
    {
        if (program.executing)
            return null;

        if (hovTarget)
        {
            if (GetFunct(target) != hovTarget)
            {
                // deselect other target;
                var resetState = 1;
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
        if (tempFunct.GetComponent<IOGC>())
        {
            hovTarget = (IOGC)tempFunct;
            hovTarget.parentFDGC.Highlight(2);
        }

        return hovTarget;
    }

    void Deselect()
    {
        if (selectedObjectGC)
        {
            selectedObjectGC.SetState(1, 0);
            selectedObjectGC = null;
        }

        if (selectedFunction)
        {
            selectedFunction.Select(false);
            selectedFunction = null;
        }

        if (selectedVec)
        {
            // deselect var;
            selectedVec.Select(false);
            selectedVec = null;
        }

        if (selectedWP)
        {
            selectedWP.Select(false);
            selectedWP = null;
        }
    }

    // FIND Functions;
    ExprListGC GetFunct(GameObject target)
    {
        switch (target.tag)
        {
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

    void SelectUp(GameObject target)
    {
        // find parent that is a primary type (Funct/Obj/Data etc) and select it;
        switch (target.tag)
        {
            case "FUNCT":
                selectedFunction = target.transform.GetComponent<ExprListGC>();
                if (selectedFunction.ioFunct.parentFDGC.name == "main")
                {
                    CE.Close();
                    if (program.pgc.exp)
                    {
                        program.StartCoroutine(program.Executor());
                    }
                    else
                    {
                        Animation newAnim = new();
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
                selectedVec = target.transform.GetComponent<Vector.Vector>();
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

    static SemanticController FindUp(GameObject original)
    {
        switch (original.tag)
        {
            case "PRIMEENV":
                return null;
            default:
                SemanticController a = original.GetComponent<SemanticController>();
                if (a)
                    return a;
                return FindUp(original.transform.parent.gameObject);
        }
    }

    // INPUT Functions;     
    void InputHandler(int passInput)
    {
        // Menu toggle;
        if (passInput == 2 && !Settings.gear)
            if (!program.executing && program.ExecutionStack.Count > 0)
            {
                program.pgc.ClearInstances(false);
                foreach (Breadcrumbs bC in program.ExecutionStack)
                    Destroy(bC.Clock);
                program.ExecutionStack.Clear();
            }


            else
            {
                if (program.pgc.objStack[0].exp)
                    program.pgc.objStack[0].Explode(false, null);
                else
                    program.pgc.objStack[0].Explode(true, null);
            }

        // In-engine;
        if (!MM.shown || !Settings.vrMode)
        {
            if (!program.executing)
            {
                // SELECT: if mouse is down -> select;        
                if (passInput == 0)
                {
                    // deselect;
                    Deselect();
                    if (Physics.Raycast(ray, out hit, Mathf.Infinity))
                    {
                        if (hit.transform.tag == "BOUNDINGBOX")
                            SelectUp(hit.transform.gameObject); // get parent function/obj/data -> select;
                    }
                    else if (!Settings.vrMode)
                    {
                        StartCoroutine(ccD.ZoomTo(gameObject, Settings.camCD)); // reset view to overhead;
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
                    if (!program.pgc.objStack[0].exp)
                        program.pgc.objStack[0].Explode(true, null);
                    else
                        program.pgc.objStack[0].Explode(false, null);
            }
            else
            {
                // Time controls;              
                if (!Settings.paused)
                    if (passInput < 2)
                        foreach (Breadcrumbs bC in program.ExecutionStack)
                        {
                            if (passInput == 0)
                            {
                                /*
                                bC.crumb -= System.Convert.ToInt32(.05f * (float)bC.Count);
                                if (bC.crumb < 0)
                                    bC.crumb = 0;
                                    */
                            }

                            if (passInput == 1)
                            {
                                MM.FadeOut(MM.FF);
                                program.pgc.ClearInstances(true);

                                // Set future jump point;
                                bC.jumpPoint = bC.crumb + Convert.ToInt32(.05f * bC.Count);
                                if (bC.jumpPoint > bC.Count - 2)
                                    bC.jumpPoint = bC.Count - 2;
                            }
                        }

                if (passInput == 3)
                {
                    //pause/unpause;
                    MM.FadeOut(MM.Pause);
                    Settings.SetPause();
                }
            }
        }
        else
        {
            // In Menu;

            // Change menu item down;
            if (passInput == 3)
                MM.ScrollMenuItemDown();

            // Set Theme;
            if (MM.currMenuItem == 0)
            {
                if (passInput == 1)
                    if (MM.shown)
                        MM.ScrollTheme(false);

                if (passInput == 0)
                    if (MM.shown)
                        MM.ScrollTheme(true);
            }

            // Speed adjustment;
            if (MM.currMenuItem == 2)
            {
                if (passInput == 1)
                    Time.timeScale += .2f;
                if (passInput == 0)
                    Time.timeScale -= .2f;
            }
        }
    }

    // UPDATE;
    void Update()
    {
        if (CE.gameObject.activeInHierarchy)
            if (Mouse.current.rightButton.wasPressedThisFrame || Keyboard.current.pageDownKey.wasPressedThisFrame)
                CE.Close();
            else
                return;

        // MOUSE ..............
        // HIGHLIGHT: create ray from mouse point and test if it intersects with object;
        ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());

        if (Physics.Raycast(ray, out hit, Mathf.Infinity))
        {
            if (hit.transform.tag == "BOUNDINGBOX")
                HoverHighlight(hit.transform.gameObject); // highlight target;
        }
        else
        {
            if (hovTarget)
            {
                // ray has passed out of hov Target -> de-highlight;                
                var resetState = 1;
                if (hovTarget.parentFDGC.inactive)
                    resetState = 3;
                hovTarget.parentFDGC.Highlight(resetState);
                hovTarget = null;
            }
        }

        // Input Handler Mapping;
        if (Mouse.current.leftButton.wasPressedThisFrame || Keyboard.current.pageUpKey.wasPressedThisFrame || Keyboard.current.leftArrowKey.wasPressedThisFrame)
            InputHandler(0); // "Left Click";
        if (Mouse.current.rightButton.wasPressedThisFrame || Keyboard.current.pageDownKey.wasPressedThisFrame || Keyboard.current.rightArrowKey.wasPressedThisFrame)
            InputHandler(1); // "Right Click";
        if (Keyboard.current.bKey.wasPressedThisFrame || Keyboard.current.periodKey.wasPressedThisFrame || Keyboard.current.f1Key.wasPressedThisFrame ||
            Keyboard.current.upArrowKey.wasPressedThisFrame)
            InputHandler(2); // "Up Arrow";
        if (Keyboard.current.f5Key.wasPressedThisFrame || Keyboard.current.downArrowKey.wasPressedThisFrame)
            InputHandler(3); // "Down Arrow";

        // KEYBOARD............
        if (Keyboard.current.numpadEnterKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame)
            if (program.pgc.exp)
                program.StartCoroutine(program.Executor());
            else
                program.pgc.Explode(true, null);

        if (Keyboard.current.spaceKey.wasPressedThisFrame)
            Settings.SetPause(); //pause/unpause;

        if (Keyboard.current.numpad0Key.wasPressedThisFrame || Keyboard.current.numpad1Key.wasPressedThisFrame ||
            Keyboard.current.numpad2Key.wasPressedThisFrame || Keyboard.current.numpad3Key.wasPressedThisFrame ||
            Keyboard.current.numpad4Key.wasPressedThisFrame || Keyboard.current.numpad5Key.wasPressedThisFrame ||
            Keyboard.current.numpad6Key.wasPressedThisFrame || Keyboard.current.numpad7Key.wasPressedThisFrame ||
            Keyboard.current.numpad8Key.wasPressedThisFrame || Keyboard.current.numpad8Key.wasPressedThisFrame)
        {
            int tempVal = 0;
            if (Keyboard.current.numpad1Key.wasPressedThisFrame)
                tempVal = 1;
            else if (Keyboard.current.numpad2Key.wasPressedThisFrame)
                tempVal = 2;
            else if (Keyboard.current.numpad3Key.wasPressedThisFrame)
                tempVal = 3;
            else if (Keyboard.current.numpad4Key.wasPressedThisFrame)
                tempVal = 4;
            else if (Keyboard.current.numpad5Key.wasPressedThisFrame)
                tempVal = 5;
            else if (Keyboard.current.numpad6Key.wasPressedThisFrame)
                tempVal = 6;
            else if (Keyboard.current.numpad7Key.wasPressedThisFrame)
                tempVal = 7;
            else if (Keyboard.current.numpad8Key.wasPressedThisFrame)
                tempVal = 8;
            else if (Keyboard.current.numpad9Key.wasPressedThisFrame)
                tempVal = 9;

            if (selectedWP)
            {
                accumulator *= 10;
                accumulator += tempVal;
                Debug.Log(accumulator);
            }
        }
    }

    Bounds GlobalBounds()
    {
        Bounds global = new()
        {
            center = Vector3.zero
        };

        var allBounds = GameObject.FindGameObjectsWithTag("BOUNDINGBOX");
        foreach (GameObject GO in allBounds)
            global.Encapsulate(GO.GetComponent<Renderer>().bounds);

        return global;
    }
}