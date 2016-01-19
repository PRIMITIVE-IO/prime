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
    protected List<Renderer> outlineModels = new List<Renderer>(); // container of outline models in funct for lighting;
    protected List<Renderer> backModels = new List<Renderer>(); // container for back models;
    protected List<Renderer> OpList = new List<Renderer>(); // container of operation gameobjects;
    public List<Renderer> machineModels = new List<Renderer>(); // container of machinery models;
    public List<StraightLink> internalLinks = new List<StraightLink>();

    public Stack<GameObject> Clones = new Stack<GameObject>();
    protected GameObject CloneParent;
    protected GameObject graphicalGO;
    public List<LinkGroup> myReturnLinks = new List<LinkGroup>();

    public Text label;

    // Inside function;    
    public List<Waypoint> routingWPs = new List<Waypoint>(); // list of routing waypoints (paths inside of function);
    public List<Vector> varList = new List<Vector>(); // list of vars currently in function;

    // State Vars;
    public int totalInp = 0;
    public bool Hold = true;
    public int state = 1;
    public int backType;
    protected bool cycling = false;

    // Calibration Vars;
    protected float LW = .5f * Settings.globalScale;
    protected float stackD = 1f * Settings.globalScale;

    public Color[] outlineColorList = new Color[5] { Settings.noColor, Settings.offColor2, Settings.onColor, Settings.dimColor2, Settings.errorColor };
    public Color[] backColorList = new Color[5] { Settings.noColor, Settings.offColor2, Settings.backColor, Settings.dimColor2, Settings.errorColor };
    public Color[] machColorList = new Color[5] { Settings.noColor, Settings.offColor, Settings.backColor, Settings.dimColor2, Settings.errorColor };

    // INIT Functions;
    public void InitContGOs() {
        graphicalGO = new GameObject();
        graphicalGO.transform.SetParent(transform, false);
        graphicalGO.name = "Models";

        Clones.Push(graphicalGO);

        CloneParent = new GameObject();
        CloneParent.transform.SetParent(transform, false);
        CloneParent.name = "clones";
        graphicalGO.transform.parent = CloneParent.transform;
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

        foreach (Polygon outline in back.outlines) {
            outline.transform.SetParent(graphicalGO.transform, false);
            outlineModels.Add(outline.rend);
        }

        foreach (Polygon flatBase in back.flatBases) {
            flatBase.transform.SetParent(graphicalGO.transform, false);
            backModels.Add(flatBase.rend);
        }

        if (backType == 3)
            back.flatBases[0].transform.Translate(Vector3.back * LW * .5f);

    }

    public virtual void DrawMachinery() {
        // init colors of machine models;
        SetColor(machineModels, machColorList[1], 1f);

        label = Items.NewText(name, false, 20, TextAnchor.MiddleLeft);
        label.transform.SetParent(transform, false);
        label.gameObject.SetActive(false);

        returnWP.OrientName(0);

        // determine function bounding box as last init step;
        GetBoundingBox();
    }

    // ACTION Functions;
    public override IEnumerator GraphicalError() {
        if (shown)
            yield return StartCoroutine(SetState(4, 0));
        else
            yield return StartCoroutine(GetIOFunct().GraphicalError());
    }

    public virtual void SmartReturn() {
        //  ExprSemanticController esc = GetComponent<ExprSemanticController>();

        // base return function ensures that final var0 gets moved to parent function;
        StartCoroutine(SetState(0, Settings.realCountDown));

    }

    public virtual void SmartClone() {
        GameObject modelClone = Instantiate(Clones.Peek());
        modelClone.transform.parent = CloneParent.transform;
        float offset = 0f;
        if (!Settings.vrMode)
            offset = 1f;
        modelClone.transform.position = new Vector3(Clones.Peek().transform.position.x + offset, Clones.Peek().transform.position.y + stackD, Clones.Peek().transform.position.z + offset);
        modelClone.transform.rotation = CloneParent.transform.rotation;

        Clones.Push(modelClone);

    }

    public virtual void SmartDestroy() {
        GameObject mc = Clones.Pop();
        Destroy(mc);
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

        if (baseF)
            StartCoroutine(SetState(newState, Settings.countDown));// only highlight if base function;

    }

    public virtual IEnumerator SetState(int passState, int passCD) {
        state = passState;

        // animate;
        for (int ii = passCD; ii > 1; ii--) {
            Stater(1f / ii);
            yield return new WaitForFixedUpdate();
        }

        // on complete;
        Stater(1f);
        if (state == 0) {
            //StopAllCoroutines();
        }
    }

    public override void Show(bool passShow) {
        base.Show(passShow);

        foreach (var clone in Clones)
            clone.gameObject.SetActive(shown);

        foreach (Vector vec in varList)
            vec.Show(shown);

        if (GetComponent<CallFunct>()) {
            //label.gameObject.SetActive(shown);
        }
        else {
            foreach (LinkGroup lg in myReturnLinks)
                lg.Show(shown);


            // This is messing up the internal links;
            //
            //
            foreach (StraightLink sL in internalLinks)
                sL.Show(passShow);

            foreach (Transform child in transform) // this should be more targeted...;
                if (child.GetComponent<LinkGroup>())
                    child.GetComponent<LinkGroup>().Show(shown);

        }
    }

    protected IEnumerator Discharge(int passCD) {
        foreach (Renderer rend in machineModels) {
            rend.material.color = Settings.onColor;
        }

        // animate;
        for (int ii = passCD; ii > 0; ii--) {
            foreach (Renderer rend in machineModels) {
                rend.material.color = Color.Lerp(rend.material.color, Settings.dimColor, (float)(passCD - ii) / passCD);
            }
            yield return new WaitForFixedUpdate();
        }

        // on complete;
        foreach (Renderer rend in machineModels) {
            rend.material.color = Settings.dimColor;
        }
    }

    public void HoldChildren(bool passHold) {
        Hold = passHold;

        if (name != "COMP") {
            foreach (Monad child in inputs)
                if (child.GetComponent<Function>())
                    child.GetComponent<Function>().HoldChildren(passHold);
        }
        else {
            if (inputWPs[0].childFunct) {
                if (inputWPs[0].childFunct.GetComponent<Function>())
                    inputWPs[0].childFunct.GetComponent<Function>().HoldChildren(passHold);
            }
            if (inputWPs[1].childFunct) {
                if (inputWPs[1].childFunct.GetComponent<Function>())
                    inputWPs[1].childFunct.GetComponent<Function>().HoldChildren(passHold);
            }
        }

    }

    // ANIMATION Functions;
    protected override void Exploder(float lerp) {
        currLerp = lerp;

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

    void Stater(float lerp) {
        SetColor(outlineModels, outlineColorList[state], lerp);
        SetColor(backModels, backColorList[state], lerp);

        // set all Operators to pass state;
        SetColor(OpList, outlineColorList[state], lerp);
    }

    protected void SetColor(List<Renderer> passRendList, Color setColor, float lerp) {
        foreach (Renderer rend in passRendList) {
            if (rend.material.HasProperty("_Color") && rend.tag != "TRIT")
                rend.material.SetColor("_Color", Color.Lerp(rend.material.color, setColor, lerp));
        }
    }

    public IEnumerator Cycle() {
        // toggle between on color and 1/2 off color to display "waiting" state;
        cycling = true;
        int cycCD = Settings.cycleCD;
        Color midCol = Color.Lerp(backColorList[1], backColorList[state], .5f);

        // animate to mid color;
        for (int ii = cycCD; ii > 0; ii--) {
            SetColor(backModels, midCol, (float)(cycCD - ii) / cycCD);
            yield return new WaitForFixedUpdate();
        }

        // animate to on color;
        for (int jj = cycCD; jj > 0; jj--) {
            SetColor(backModels, backColorList[state], (float)(cycCD - jj) / cycCD);
            yield return new WaitForFixedUpdate();
        }
        SetColor(backModels, backColorList[state], 1f);

        // restart cycle;
        if (cycling)
            StartCoroutine(Cycle());
        else
            SetColor(backModels, backColorList[1], 0);
    }

    // BOUNDS Computation;
    public override void GetBoundingBox() {
        // get bounding box of function AFTER all sub GOs have been initialized;
        boundingBox = Items.NewBoundingBox();
        Bounds bounds = GetBounds();
        boundingBox.SetSize(bounds.center, bounds.size);
        boundingBox.transform.SetParent(transform);
        boundingBox.transform.localEulerAngles = Vector3.zero;
        boundingBox.rend.enabled = false;
    }

    Bounds GetBounds() {
        // only get bounds once at Awake();
        // save orientation values;
        Quaternion curr = transform.rotation;
        transform.eulerAngles = Vector3.zero;

        // First find a center for bounds;
        Vector3 center = Vector3.zero;
        foreach (Renderer model in outlineModels)
            center += model.bounds.center;
        center /= outlineModels.Count; //center is average center of children

        //calculate the bounds by creating a zero sized 'Bounds' at center; 
        Bounds bounds = new Bounds(center, Vector3.zero);

        foreach (Renderer model in outlineModels)
            bounds.Encapsulate(model.bounds);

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