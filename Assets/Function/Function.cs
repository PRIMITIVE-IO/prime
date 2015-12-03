using UnityEngine;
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
    protected List<Renderer> machineModels = new List<Renderer>(); // container of machinery models;

    public Stack<GameObject> Clones = new Stack<GameObject>();
    GameObject CloneParent;

    public TypogenicText label;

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
    protected float LW = .5f;
    protected Color[] outlineColorList = new Color[3] { Settings.noColor, Settings.offColor2, Settings.onColor };
    protected Color[] backColorList = new Color[3] { Settings.noColor, Settings.offColor2, Settings.backColor };




    // INIT Functions;
    public virtual void DrawBase() {
        // gets overridden by Hold/NSplit;
        Back back = new Back();
        if (backType == 0) {
            back.DrawBackCirc(baseF);
        }
        else if (backType == 2) {
            back.DrawBackTwo(baseF);
        }


        foreach (Polygon outline in back.outlines) {
            outline.transform.parent = transform;
            outline.transform.localPosition = Vector3.zero;
            outlineModels.Add(outline.rend);
        }

        foreach (Polygon flatBase in back.flatBases) {
            flatBase.transform.parent = transform;
            flatBase.transform.localPosition = Vector3.zero;
            backModels.Add(flatBase.rend);
        }

        if (backType == 2) {
            backModels[0].transform.localScale = new Vector3((Settings.varD1 - LW) / Settings.varD1, 0f, .9792f);
            backModels[0].transform.Translate(Vector3.back * LW * .5f);
        }
    }

    public virtual void DrawMachinery() {
        // init colors of machine models;
        SetColor(machineModels, backColorList[1], 1f);

        // determine function bounding box as last init step;
        GetBoundingBox();
        label = Items.NewText(name, 0, 0, 20f, TTextAlignment.Left, true);
        label.transform.parent.parent = transform;
        label.gameObject.SetActive(false);
    }

    public void GroupChildren()
    {
        GameObject graphicalGO = new GameObject();
        graphicalGO.transform.parent = transform;
        graphicalGO.name = "Models";

        foreach (var model in outlineModels)
        {
            var rover = model.transform;
            while (rover.parent != transform)
            {
                rover = rover.parent.transform;
            }
            rover.parent = graphicalGO.transform;
        }
        foreach (var model in backModels)
        {
            var rover = model.transform;
            while (rover.parent != transform)
            {
                rover = rover.parent.transform;
            }
            rover.parent = graphicalGO.transform;
        }
        foreach (var model in OpList)
        {
            var rover = model.transform;
            while (rover.parent != transform)
            {
                rover = rover.parent.transform;
            }
            rover.parent = graphicalGO.transform;
        }
        foreach (var model in machineModels)
        {
            var rover = model.transform;
            while (rover.parent != transform)
            {
                rover = rover.parent.transform;
            }
            rover.parent = graphicalGO.transform;
        }

        Clones.Push(graphicalGO);

        CloneParent = new GameObject();
        CloneParent.transform.parent = transform;
        CloneParent.name = "clones";
        graphicalGO.transform.parent = CloneParent.transform;
    }


    // ACTION Functions;
    public virtual void SmartReturn()
    {
#warning i dont know what this even does..
        ExprSemanticController esc = GetComponent<ExprSemanticController>();

        // base return function ensures that final var0 gets moved to parent function;
        StartCoroutine(SetState(0, Settings.countDown));

//#warning value in data vec will be wrong.
       // DataVec sendMe = Items.NewData(esc.val);

        // give Var0 to return function;
        if (returnLinks.Count > 0)
        {
            // if return has a link -> send var along path;     
            //returnWP.transform.parent = returnLinks[0].transform;
            //returnWP.SendVec(Settings.countDown);
            //returnLinks[0].StartCoroutine(returnLinks[0].SendAB(sendMe, Settings.countDown));
        }
        else
        {
            // add var to function var list and WP transform;
            //returnToWP.Show(true, true, false);
            //returnToWP.ReceiveVec(returnWP.passenger, 0);
            //throw new System.Exception();
        }
    }


    //public virtual void Return() {
    //    throw new System.Exception();
    //    // base return function ensures that final var0 gets moved to parent function;
    //    StartCoroutine(SetState(0, Settings.countDown));

    //    // give Var0 to return function;
    //    if (returnLink) {
    //        // if return has a link -> send var along path;     
    //        returnWP.transform.parent = returnLink.transform;
    //        returnLink.StartCoroutine(returnLink.SendAB(returnWP.passenger, Settings.countDown));
    //    }
    //    else {
    //        // add var to function var list and WP transform;
    //        returnToWP.Show(true, true, false);
    //        returnToWP.ReceiveVec(returnWP.passenger, 0);
    //    }
    //}

    //public virtual void Solve() {
    //    // used by functions (exception: holding cont);
    //    // each Solve() has own procedure;

    //    throw new System.Exception();
    //}

    public virtual void SmartClone()
    {
        GameObject modelClone = Instantiate(Clones.Peek());
        modelClone.transform.parent = CloneParent.transform;
        modelClone.transform.position = new Vector3(Clones.Peek().transform.position.x + 1f, Clones.Peek().transform.position.y + 10f, Clones.Peek().transform.position.z + 1f);
        modelClone.transform.rotation = CloneParent.transform.rotation;

        Clones.Push(modelClone);

        foreach (var rl in returnLinks)
            rl.SmartClone();
    }

    public virtual void SmartDestroy()
    {
        GameObject mc = Clones.Pop();
        Destroy(mc);
    }

    //public virtual Function Clone(FunctCont cloneFuncCont, int numInp)
    //{
    //    throw new System.NotSupportedException();
    //    // clones this function (IO not cloned);
    //    Function newF = Items.NewFunct(name, false, numInp);

    //    // find index of function to be returned to and match with subfunctlist of cloned FunctC;
    //    int retToInd = GetIOFunct().parentFunctCont.monadList.IndexOf(returnTo);

    //    // set clone's returnTo WP based on base returnTo WP;
    //    if (returnTo)
    //    {
    //        if (returnTo.returnWP == returnToWP)
    //        {
    //            // return is return WP;
    //            cloneFuncCont.AddFunct(newF, cloneFuncCont.monadList[retToInd].returnWP);
    //        }
    //        else
    //        {
    //            // return is in input WPs;
    //            int wpInd = returnTo.inputWPs.IndexOf(returnToWP);
    //            cloneFuncCont.AddFunct(newF, cloneFuncCont.monadList[retToInd].inputWPs[wpInd]);
    //        }
    //    }

    //    // clone constants in funct;
    //    Vector newDat;
    //    int datWPind;
    //    foreach (Vector dat in varList)
    //    {
    //        newDat = dat.Clone();
    //        datWPind = inputWPs.IndexOf(dat.parentWay);
    //        newF.inputWPs[datWPind].ReceiveVec(newDat, 0);
    //        newF.KillLink(newF.inputWPs[datWPind]);
    //    }

    //    return newF;
    //}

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
    }

    public void KillLink(Waypoint passWay) {
        // kills the input link that function is landing on top of;
        if (passWay.myReceiveLink) {
            GetIOFunct().InpLinks.Remove(passWay.myReceiveLink); // remove this linkCont from IO list;
            GetIOFunct().inputWPs.Remove(passWay.myReceiveLink.waypoints[0]); // remove 1st wp from IO list;
            Destroy(passWay.myReceiveLink.waypoints[0].labelText.transform.parent.gameObject); // destroy wp0 name container;
            Destroy(passWay.myReceiveLink.waypoints[0].labelText.gameObject); // destroy wp0 name;
            passWay.myReceiveLink.waypoints[0].labelText = null;
            passWay.myReceiveLink.waypoints[0].refLinks.Remove(passWay.myReceiveLink);
            passWay.myReceiveLink.waypoints[1].refLinks.Remove(passWay.myReceiveLink);
            Destroy(passWay.myReceiveLink.waypoints[0].gameObject);//destroy first wp -> io wp;				
            Destroy(passWay.myReceiveLink.transform.gameObject);
            passWay.myReceiveLink.waypoints.Clear();
            passWay.myReceiveLink.StopAllCoroutines();
            GetIOFunct().totalInp--;
            passWay.myReceiveLink = null;
        }
    }

    public virtual void Select(bool select) {
        int newState = 1;
        if (select) {
            newState = 2;
        }

        if (baseF) {
            // only highlight if base function;
            StartCoroutine(SetState(newState, Settings.countDown));

            if (name != "IO") {
                // (De)ativate and blink each input link in function;
                foreach (Waypoint way in inputWPs) {
                    if (way.labelText && way.myReceiveLink) {
                        way.labelText.gameObject.SetActive(select);
                        way.myReceiveLink.startWP.labelText.gameObject.SetActive(select);
                        if (select) {
                            way.myReceiveLink.Show(select);
                            way.myReceiveLink.StartCoroutine(way.myReceiveLink.SetState(2, Settings.countDown));
                            way.myReceiveLink.StartCoroutine(way.myReceiveLink.Blink(Settings.countDown));
                            way.myReceiveLink.transform.localPosition = new Vector3(way.myReceiveLink.transform.localPosition.x, 1f, way.myReceiveLink.transform.localPosition.z); // pop up;
                        }
                        else {
                            way.myReceiveLink.StartCoroutine(way.myReceiveLink.SetState(1, 0));
                            way.myReceiveLink.transform.localPosition = new Vector3(way.myReceiveLink.transform.localPosition.x, 0f, way.myReceiveLink.transform.localPosition.z); // set down;
                            way.myReceiveLink.Show(select);
                        }
                    }
                }
            }
        }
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
        {
            clone.gameObject.SetActive(shown);
        }

#warning not sure what these do
        if (baseF)
        {
            foreach (Vector vec in varList)
            {
                vec.Show(shown);
            }
        }
        if (name == "CALL")
        {
            label.gameObject.SetActive(shown);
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
            foreach (Monad child in inputs) {
                if (child.GetComponent<Function>()) {
                    child.GetComponent<Function>().HoldChildren(passHold);
                }
            }
        }
        else {
            if (inputWPs[0].childFunct) {
                if (inputWPs[0].childFunct.GetComponent<Function>()) {
                    inputWPs[0].childFunct.GetComponent<Function>().HoldChildren(passHold);
                }
            }
            if (inputWPs[1].childFunct) {
                if (inputWPs[1].childFunct.GetComponent<Function>()) {
                    inputWPs[1].childFunct.GetComponent<Function>().HoldChildren(passHold);
                }
            }
        }

#warning may cause problems
        //if (!Hold && varList.Count == totalInp) {
        //    Solve();
        //}

    }

    public virtual bool CheckSolve() {
        if (varList.Count == totalInp && !Hold) {
            // all inputs and open -> solve after delay to allow var exp;
            if (varList.Count > 1) {
                foreach (Vector vec in varList) {
                    vec.Toggle(true, Settings.countDown);
                }
                StartCoroutine(DelaySolveCall(Settings.countDown));
            }
            else {
#warning may cause problems
                //Solve();
            }
            return true;
        }
        return false;
    }

    protected IEnumerator DelaySolveCall(int passCD) {
        StartCoroutine(SetState(2, 0));
        for (int ii = passCD; ii > 0; ii--) {
            yield return new WaitForFixedUpdate();
        }

        //on complete;
#warning may cause problems
        // Solve();

    }

    // ANIMATION Functions;
    protected override void Exploder(float lerp) {
        currLerp = lerp;

        // either move function to "home position" in overall function / or local zero;
        foreach (Waypoint inpWP in inputWPs) {
            if (exp) {
                inpWP.MoveTo(Vector3.Lerp(inpWP.transform.localPosition, inpWP.homePos, lerp));
            }
            else {
                inpWP.MoveTo(Vector3.Lerp(inpWP.transform.localPosition, Vector3.zero, lerp));
            }
        }
        foreach (Waypoint rouWP in routingWPs) {
            if (exp) {
                rouWP.MoveTo(Vector3.Lerp(rouWP.transform.localPosition, rouWP.homePos, lerp));
            }
            else {
                rouWP.MoveTo(Vector3.Lerp(rouWP.transform.localPosition, Vector3.zero, lerp));
            }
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
            if (rend.material.HasProperty("_Color") && rend.tag != "TRIT") {
                rend.material.SetColor("_Color", Color.Lerp(rend.material.color, setColor, lerp));
            }
        }
    }

    protected IEnumerator Cycle() {
        // toggle between on color and 1/2 off color to display "waiting" state;
        cycling = true;
        int cycCD = Settings.cycleCD;
        Color midCol = Color.Lerp(backColorList[1], backColorList[2], .5f);

        // animate to mid color;
        for (int ii = cycCD; ii > 0; ii--) {
            SetColor(backModels, midCol, (float)(cycCD - ii) / cycCD);
            yield return new WaitForFixedUpdate();
        }

        // animate to on color;
        for (int jj = cycCD; jj > 0; jj--) {
            SetColor(backModels, backColorList[2], (float)(cycCD - jj) / cycCD);
            yield return new WaitForFixedUpdate();
        }
        SetColor(backModels, backColorList[2], 1f);

        // restart cycle;
        if (cycling)
            StartCoroutine(Cycle());
        else
        {
            SetColor(backModels, backColorList[1],0);
        }
    }

    // REFERENCE Functions;
    public override IOFunct GetIOFunct() {
        if (ioFunct) {
            return ioFunct;  // if IO funct has been set -> return;
        }

        // Recurse until top ioFunct is hit;
        if (name == "IO") {
            ioFunct = (IOFunct)this;
            return ioFunct;
        }

        if (!returnTo) {
            return null;
        }
        else {
            ioFunct = returnTo.GetIOFunct();
            return ioFunct;
        }
    }

}