using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

/* FUNCTION is base class for all function types; 
 * Extends from Monad;
 * Extended by: IO, Call, Hold, Comp, Add, Mult, etc..;
 * Function has base geometry and "machine" geometry for animation purposes;
 * Function functions include solve, return, and integration functions;
 */

public abstract class Function : Monad {

    // Persistent Objects;
    // Objects that build function;
    protected List<Polygon> outlineModels = new List<Polygon>(); // container of outline models in funct for lighting;
    protected List<Polygon> backModels = new List<Polygon>(); // container for back models;
    protected List<Polygon> OpList = new List<Polygon>(); // container of operation gameobjects;
    public List<Polygon> machineModels = new List<Polygon>(); // container of machinery models;
    public List<StraightLink> internalLinks = new List<StraightLink>();
    public List<StraightLink> shiftLinks = new List<StraightLink>();

    public Stack<GameObject> Clones = new Stack<GameObject>();
    protected GameObject CloneParent;
    protected GameObject baseGO;

    //   public Text label;

    // Inside function;    
    public List<Waypoint> routingWPs = new List<Waypoint>(); // list of routing waypoints (paths inside of function);
    public List<Vector> varList = new List<Vector>(); // list of vars currently in function;

    // State Vars;
    public int totalInp = 0;
    public bool Hold = true;
    public int state = 1;
    public int backType;
    protected bool cycling = false;
    public Coroutine cycler;
    public bool reset = false;

    // Calibration Vars;
    protected float LW = .5f * Settings.globalScale;
    protected float stackD = 1f * Settings.globalScale;
    public static float machThick = .5f * Settings.globalScale;

    public Color[] outlineColorList = new Color[5] { Settings.noColor, Settings.outOffColor, Settings.onColor, Settings.dimColor, Settings.errorColor };
    public Color[] backColorList = new Color[5] { Settings.noColor, Settings.backOffColor, Settings.backOnColor, Settings.dimColor, Settings.errorColor };
    public Color[] machColorList = new Color[5] { Settings.noColor, Settings.offColor, Settings.backOnColor, Settings.dimColor, Settings.errorColor };

    // INIT Functions;
    public void InitContGOs() {
        baseGO = new GameObject();
        baseGO.transform.SetParent(transform, false);
        baseGO.transform.SetParent(transform, false);

        CloneParent = new GameObject();
        CloneParent.transform.SetParent(transform, false);
        CloneParent.name = "clones";

    }

    public virtual void DrawBase() {
        // gets overridden by Hold, Comp;
        Back back = new Back();
        if (backType == 0)
            back.DrawBackCirc(baseF);
        else if (backType == 2)
            back.DrawBackTwo(baseF);
        else if (backType == 3)
            back.DrawCompBack(baseF);
        else if (backType == 4)
            back.DrawCallBack(baseF);

        foreach (Polygon outline in back.outlines) {
            outline.transform.SetParent(baseGO.transform, false);
            outline.colorList = outlineColorList;
            outlineModels.Add(outline);
        }

        foreach (Polygon flatBase in back.flatBases) {
            flatBase.transform.SetParent(baseGO.transform, false);
            flatBase.colorList = backColorList;
            backModels.Add(flatBase);
        }

        if (backType == 3) {
            back.flatBases[0].transform.Translate(Vector3.back * LW * .5f);
            back.flatBases[1].transform.localPosition = new Vector3(inputWPs[1].transform.localPosition.x, 0f, inputWPs[1].transform.localPosition.z);
            back.flatBases[2].transform.localPosition = new Vector3(LW, 0f, -LW * .5f);
            back.flatBases[3].transform.localPosition = new Vector3(inputWPs[0].transform.localPosition.x, 0f, inputWPs[0].transform.localPosition.z);
            back.flatBases[4].transform.localPosition = new Vector3(-LW, 0f, -LW * .5f);
        }

    }

    public virtual void DrawMachinery() {
        // init colors of machine models;
        SetStates(machineModels, 1, 0);

        //  label = Items.NewText(name, false, 20, TextAnchor.MiddleLeft, true);
        //  label.transform.SetParent(transform, false);
        //  label.gameObject.SetActive(false);

        returnWP.OrientName(0);

        if (name != "IO")
            foreach (Link l in internalLinks)
                l.Show(false, false);

        // determine function bounding box as last init step;
        GetBoundingBox();
    }

    // ACTION Functions;
    public override IEnumerator GraphicalError() {
        if (shown)
            yield return StartCoroutine(SetState(4, 0));
        else
            yield return GetIOFunct().StartCoroutine(GetIOFunct().GraphicalError());
    }

    public virtual void SmartReturn() {
        //  ExprSemanticController esc = GetComponent<ExprSemanticController>();

        // base return function ensures that final var0 gets moved to parent function;
        StartCoroutine(SetState(0, Settings.realCountDown));

    }

    public virtual void SmartClone() {
        GameObject modelClone = Instantiate(baseGO);
        modelClone.transform.SetParent(CloneParent.transform, false);
        float offset = 0f;
        if (!Settings.vrMode)
            offset = 1f * Settings.globalScale;
        if (Clones.Count > 0)
            modelClone.transform.position = new Vector3(Clones.Peek().transform.position.x + offset, Clones.Peek().transform.position.y + stackD, Clones.Peek().transform.position.z + offset);
        else
            modelClone.transform.position = new Vector3(baseGO.transform.position.x + offset, baseGO.transform.position.y + stackD, baseGO.transform.position.z + offset);

        Clones.Push(modelClone);

    }

    public virtual void SmartDestroy() {
        if (Clones.Count > 0)
            Destroy(Clones.Pop());
    }

    public override void AddWaypoint(Waypoint passWay, Vector3 position, string wayType) {
        base.AddWaypoint(passWay, position, wayType);

        switch (wayType) {
            case "I":
                totalInp++; // check for solving;
                break;
            case "O":
                routingWPs.Add(passWay);
                break;
            default:
                break;
        }
        passWay.OrientName(0);
    }

    public virtual void Select(bool select) {
        int newState = 1;
        if (select)
            newState = 2;

        foreach (Vector vec in varList)
            if (vec.GetComponent<DataVec>())
                vec.GetComponent<DataVec>().ShowLabel(select);

        if (baseF)
            StartCoroutine(SetState(newState, Settings.countDown));// only highlight if base function;

    }

    public virtual IEnumerator SetState(int passState, int passCD) {
        state = passState;

        SetStates(outlineModels, state, passCD);
        SetStates(backModels, state, passCD);
        SetStates(OpList, state, passCD);

        if (state == 4)
            StartCoroutine(Cycle());

        // wait loop;
        for (int ii = passCD; ii > 0; ii--)
            yield return null;

    }

    public override void Show(bool passShow) {
        base.Show(passShow);

        baseGO.SetActive(shown);

        foreach (GameObject go in Clones)
            go.SetActive(shown);

        foreach (Vector vec in varList)
            vec.Show(shown);

        foreach (LinkGroup lG in myReturnLGs)
            lG.Show(shown);

        if (reset && gameObject.activeInHierarchy) {
            StartCoroutine(SetState(state, 0));
            reset = false;
            foreach (Waypoint inpWP in inputWPs) {
                if (inpWP.childFunct)
                    inpWP.childFunct.Show(true);
            }
        }
    }

    protected void Discharge(int passCD) {
        foreach (Polygon poly in machineModels) {
            poly.SetState(2, 0);
            poly.SetState(1, passCD);
        }

    }

    // ANIMATION Functions;
    public override void Exploder(float lerp) {
        // either move function to "home position" in overall function / or local zero;
        foreach (Waypoint inpWP in inputWPs) {
            if (exp)
                inpWP.MoveTo(Vector3.Lerp(inpWP.transform.localPosition, inpWP.homePos, lerp));
            else
                inpWP.MoveTo(Vector3.Lerp(inpWP.transform.localPosition, Vector3.zero, lerp));
        }
        foreach (Waypoint rouWP in routingWPs) {
            if (exp)
                rouWP.MoveTo(Vector3.Lerp(rouWP.transform.localPosition, rouWP.homePos, lerp));
            else
                rouWP.MoveTo(Vector3.Lerp(rouWP.transform.localPosition, Vector3.zero, lerp));
        }

    }

    protected void SetStates(List<Polygon> passPolyList, int passState, int passCD) {
        foreach (Polygon poly in passPolyList)
            poly.SetState(passState, passCD);
    }

    public void ResetColors() {
        outlineColorList = new Color[5] { Settings.noColor, Settings.outOffColor, Settings.onColor, Settings.dimColor, Settings.errorColor };
        backColorList = new Color[5] { Settings.noColor, Settings.backOffColor, Settings.backOnColor, Settings.dimColor, Settings.errorColor };
        machColorList = new Color[5] { Settings.noColor, Settings.offColor, Settings.backOnColor, Settings.dimColor, Settings.errorColor };

        foreach (Polygon poly in outlineModels)
            poly.colorList = outlineColorList;
        foreach (Polygon poly in backModels)
            poly.colorList = backColorList;
        foreach (Polygon poly in machineModels)
            poly.colorList = machColorList;
        foreach (Polygon poly in OpList) {
            poly.colorList = backColorList;
            if (name == "MULT" || name == "MOD") {
                poly.colorList[1] = machColorList[1];
                poly.colorList[2] = machColorList[1];
            }
        }

        SetStates(outlineModels, state, 0);
        SetStates(backModels, state, 0);
        SetStates(machineModels, state, 0);
        SetStates(OpList, state, 0);
    }

    public void DullOutline() {
        SetStates(outlineModels, 1, 0);
    }

    public IEnumerator Cycle() {
        // toggle between on color and 1/2 off color to display "waiting" state;
        cycling = true;
        int cycCD = Settings.cycleCD;
        foreach (Polygon poly in backModels)
            poly.colorList[3] = Color.Lerp(backColorList[1], backColorList[2], .5f);

        // animate to mid color;
        SetStates(backModels, 3, cycCD);
        for (int ii = cycCD; ii > 0; ii--)
            yield return null;

        // animate to on color;
        SetStates(backModels, 1, cycCD);
        for (int jj = cycCD; jj > 0; jj--)
            yield return null;

        SetStates(backModels, 1, 0);

        // restart cycle;
        if (cycling)
            cycler = StartCoroutine(Cycle());

    }

    public void StopCycle() {
        if (cycling) {
            StopCoroutine(cycler);
            cycler = null;
            cycling = false;
            StartCoroutine(SetState(1, 0));
        }
    }

    // BOUNDS Computation;
    public override void GetBoundingBox() {
        // get bounding box of function AFTER all sub GOs have been initialized;
        boundingBox = Items.NewBoundingBox();
        Bounds bounds = GetBounds();
        boundingBox.SetSize(bounds.center, new Vector3(bounds.size.x, 2f * Settings.globalScale, bounds.size.z));
        boundingBox.transform.SetParent(transform);
        boundingBox.transform.localEulerAngles = Vector3.zero;
    }

    Bounds GetBounds() {
        // only get bounds once at Awake();
        // save orientation values;
        Quaternion curr = transform.rotation;
        transform.eulerAngles = Vector3.zero;

        // First find a center for bounds;
        Vector3 center = Vector3.zero;
        foreach (Polygon model in outlineModels)
            center += model.rend.bounds.center;
        center /= outlineModels.Count; //center is average center of children

        //calculate the bounds by creating a zero sized 'Bounds' at center; 
        Bounds bounds = new Bounds(center, Vector3.zero);

        foreach (Polygon model in outlineModels)
            bounds.Encapsulate(model.rend.bounds);

        // reset orientation;
        transform.rotation = curr;
        return bounds;
    }

    // REFERENCE Functions;
    public override IOFunct GetIOFunct() {
        if (ioFunct)
            return ioFunct;  // if IO funct has been set -> return;

        // Recurse until top ioFunct is hit;
        if (name == "IO") {
            ioFunct = (IOFunct)this;
            return ioFunct;
        }

        if (!returnTo)
            return null;
        else {
            ioFunct = returnTo.GetIOFunct();
            return ioFunct;
        }
    }

    public int GetChildInd(Monad passMon) {
        foreach (Waypoint wp in inputWPs)
            if (passMon == wp.childFunct)
                return inputWPs.IndexOf(wp);

        return -1;
    }
}