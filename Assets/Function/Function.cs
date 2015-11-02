using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/* FUNCTION is base class for all function types; 
 * Extends from Monad;
 * Extended by: IO, Call, Hold, Comp, Add, Mult, etc..;
 * Function has base geometry and "machine" geometry for animation purposes;
 * Function functions include solve, return, and integration functions;
 */

public class Function : Monad {

    // Persistent Objects;
    // Objects that build function;
    protected List<Renderer> outlineModels = new List<Renderer>(); // container of outline models in funct for lighting;
    protected List<Renderer> backModels = new List<Renderer>(); // container for back models;
    protected List<Renderer> OpList = new List<Renderer>(); // container of operation gameobjects;
    protected List<Renderer> machineModels = new List<Renderer>(); // container of machinery models;
    public TypogenicText label;

    // Inside function;    
    public List<Waypoint> routingWPs = new List<Waypoint>(); // list of routing waypoints (paths inside of function);
    public List<Vector> varList = new List<Vector>(); // list of vars currently in function;

    // State Vars;
    public int totalInp = 0;
    public bool Hold = false;
    public int state = 1;
    public int backType;
    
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
            outlineModels.Add(outline.rend);
        }

        foreach (Polygon flatBase in back.flatBases) {
            flatBase.transform.parent = transform;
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

    // ACTION Functions;
    public virtual void Return() {
        // base return function ensures that final var0 gets moved to parent function;
        StartCoroutine(SetState(0, Settings.countDown));

        // give Var0 to return function;
        if (returnLink) {
            // if return has a link -> send var along path;
            int cd = Settings.countDown;
            if (name == "IO") {
                cd = Settings.countDown * 6; // faster speed over long distance;
            }
            returnLink.StartCoroutine(returnLink.SendAB(varList[0], cd));

            if (returnWP) {
                // save return wp on link and start release animation;
                returnWP.transform.parent = returnLink.transform;
                returnWP.Release(Settings.countDown);
            }
        }
        else {
            // add var to function var list and WP transform;
            returnToWP.Show(true, true, false);
            returnToWP.ReceiveVec(varList[0], 0);
        }
        varList.Clear();
    }

    public virtual void Solve() {
        // used by functions (exception: holding cont);
        // each Solve() has own procedure;
    }

    public virtual Function Clone(FunctCont cloneFuncCont) {
        // clones this function (IO not cloned);
        Function newF = Items.NewFunct(name, false, 0);

        // find index of function to be returned to and match with subfunctlist of cloned FunctC;
        int retToInd = GetIOFunct().parentFunctCont.functionList.IndexOf(returnTo);

        // set clone's returnTo WP based on base returnTo WP;
        if (returnTo) {
            if (returnTo.returnWP == returnToWP) {
                // return is return WP;
                cloneFuncCont.AddFunct(newF, cloneFuncCont.functionList[retToInd].returnWP);
            }
            else {
                // return is in input WPs;
                int wpInd = returnTo.inputWPs.IndexOf(returnToWP);
                cloneFuncCont.AddFunct(newF, cloneFuncCont.functionList[retToInd].inputWPs[wpInd]);
            }
        }

        // clone constants in funct;
        Vector newDat;
        int datWPind;
        foreach (Vector dat in varList) {
            newDat = dat.Clone();
            datWPind = inputWPs.IndexOf(dat.parentWay);
            newF.inputWPs[datWPind].ReceiveVec(newDat, 0);
            newF.KillLink(newF.inputWPs[datWPind]);
        }

        return newF;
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
            AutoDestroy();
        }
    }

    public override void Show(bool passShow) {
        base.Show(passShow);
        foreach (Renderer baseM in outlineModels) {
            baseM.gameObject.SetActive(shown);
        }
        foreach (Renderer op in OpList) {
            op.gameObject.SetActive(shown);
        }
        foreach (Renderer back in backModels) {
            back.gameObject.SetActive(shown);
        }
        foreach (Renderer mach in machineModels) {
            mach.gameObject.SetActive(shown);
        }

        foreach (Vector vec in varList) {
            vec.Show(shown);
        }
        if (name == "CALL") {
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
        int cycCD = 60;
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
        StartCoroutine(Cycle());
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