using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class CallFunct : Function {

    // Persistent Objects;
    // External;
    public IOFunct receiverIO; // IO;   

    // Waypoints;
    public Waypoint escapeWP; // WP at edge of Public membrane;
    public Waypoint intObWP; // WP between this OBJ and other OBJ at Pub mem radius;

    // Links;
    public StraightLink escLink1;
    public StraightLink escLink2;
    public LinkGroup myEscLG;

    // Internal
    Polygon spinner;
    float spinRot = 0f;
    float spacing = 5f * Settings.globalScale;

    public bool right = true;

    // calibration vars;
    float varD1 = Settings.varD1 * 2f / 3f;

    // INIT Functions;
    protected new void Awake() {
        SetMain = GameObject.FindGameObjectWithTag("MAIN").GetComponent<Main>();
        backType = 0;
        // add ret waypoint;
        AddWaypoint(Items.NewWaypoint(true, "U"), Vector3.zero, "U"); // point for return Var;
        returnWP.SetToReceive(0);

        // add mid routing wp - 0;
        Waypoint midWP = Items.NewWaypoint(false, "O");
        AddWaypoint(midWP, new Vector3(0f, 0f, -varD1 * .5f), "O");
        midWP.transform.Rotate(Vector3.up, 90f);

        // add side routing wp - 1;
        Waypoint sideWP = Items.NewWaypoint(false, "O");
        AddWaypoint(sideWP, new Vector3(varD1, 0f, -varD1 * .5f), "O");

        // dummy iWP;
        AddWaypoint(Items.NewWaypoint(true, "I"), Vector3.zero, "I");
        inputWPs[0].gameObject.SetActive(false);

        StraightLink sL = Items.NewStraightLink(returnWP, routingWPs[0], transform);
        internalLinks.Add(sL);
        routingWPs[0].myReceiveLink = sL;

        escLink1 = Items.NewStraightLink(routingWPs[0], routingWPs[1], transform);
        escLink2 = Items.NewStraightLink(routingWPs[1], routingWPs[0], transform); // second link that is temporarily linked back to [0];

        routingWPs[0].myEscLink = escLink1;
        routingWPs[1].myEscLink = escLink2;
        routingWPs[1].selfInd = 0;
    }

    public override void DrawBase() {
        // draw circle ();
        base.DrawBase();
        backModels[0].transform.Translate(Vector3.back * varD1 * .5f);
        outlineModels[0].transform.Translate(Vector3.back * varD1 * .5f);

    }

    public override void DrawMachinery() {
        // small dot at middle .;
        // );
        spinner = Items.NewPoly(false);
        spinner.DrawCirc(varD1 * .5f, .25f);
        spinner.transform.parent = graphicalGO.transform;
        spinner.transform.localPosition = new Vector3(0f, .5f * Settings.globalScale, -varD1 * .5f);
        spinner.transform.Rotate(Vector3.up, 90f);

        machineModels.Add(spinner.rend);

        base.DrawMachinery();
        label.transform.localPosition = new Vector3(varD1 * .5f + .5f * Settings.globalScale, 0f, -varD1 * .5f - 1f * Settings.globalScale);
    }

    // ACTION Functions;
    public override void SmartClone() {
        base.SmartClone();
    }

    public override void SmartDestroy() {
        base.SmartDestroy();
    }

    public override IEnumerator GraphicalSolve(params int[] values) {

        //SmartClone();

        //int count = 0;
        //foreach (Waypoint wp in inputWPs)
        //{
        //    wp.AddName();
        //    if (!wp.passenger && count > 0)
        //    {
        //        wp.ReceiveVec(Items.NewData(47), 0);
        //    }
        //    ++count;
        //}


        StartCoroutine(SetState(2, Settings.realCountDown));

        //foreach (LinkContainer sendL in sendLinks)
        //{
        //    //sendL.SmartClone();
        //    sendL.Show(true);
        //}

        // rotate switch after vars have left;
        StartCoroutine(DelaySwitch(Settings.realCountDown));

        StartCoroutine(Cycle());

        //GenericCallSemanticController gc = (GenericCallSemanticController)source;
        //List<Vector> smartVarList = new List<Vector>();
        //for (int i = 0; i < gc.Args.Count; ++i)
        //{
        //    smartVarList.Add(Items.NewData(gc.Args[i]));
        //}

        ////// send all vars to new clone of receiverIO;
        //int count = 0;
        //foreach (LinkContainer sendL in sendLinks)
        //{
        //    smartVarList[count].Toggle(false, Settings.countDown);
        //    if (count == sendLinks.Count - 1)
        //        yield return sendL.StartCoroutine(sendL.SendAB(smartVarList[count], Settings.countDown * Settings.longDMult));
        //    else
        //        sendL.StartCoroutine(sendL.SendAB(smartVarList[count], Settings.countDown * Settings.longDMult));
        //    count++;
        //}

        yield return null;
    }

    public override IEnumerator GraphicalReturn(params int[] values) {
        //receiverIO.ioFunct.AutoDestroy();

        //was checking name != sysio
        //if (GetIOFunct().parentFunctCont.parentObj)
        //{
        //    SmartReturn();
        //}

        //StopCoroutine(Cycle());
        yield return null;
    }

    public override IEnumerator GraphicalInstantSolve() {
        yield return null;
    }

    public override IEnumerator GraphicalInstantReturn() {
        yield return null;
    }

    public void Mirror() {
        right = false;
        routingWPs[1].transform.localPosition = new Vector3(-varD1, 0f, -varD1 * .5f);
        spinRot = -90f;
        spinner.transform.localRotation = Quaternion.Euler(new Vector3(0f, -180f, 0f));
        label.alignment = TextAnchor.MiddleRight;
        label.transform.localPosition = new Vector3(-varD1 * .5f - .5f * Settings.globalScale, 0f, -varD1 * .5f - 1f * Settings.globalScale);

    }

    public override void Select(bool select) {
        if (receiverIO) {
            if (select) {
                receiverIO.ioFunct.StartCoroutine(receiverIO.ioFunct.SetState(2, Settings.countDown));
                myEscLG.StartCoroutine(myEscLG.SetState(2, Settings.countDown));
            }
            else {
                receiverIO.ioFunct.StartCoroutine(receiverIO.ioFunct.SetState(1, Settings.countDown));
                myEscLG.StartCoroutine(myEscLG.SetState(1, Settings.countDown));
            }
        }
        base.Select(select);
    }

    public override IEnumerator SetState(int passState, int passCD) {
        base.StartCoroutine(base.SetState(passState, passCD));
        yield break;
    }

    public override void AutoDestroy() {
        throw new System.NotSupportedException();
        /*
        GetIOFunct().parentFunctCont.parentMem.callFuncts.Remove(this);
        escapeWP.AutoDestroy();
        receiverIO.ioFunct.CallerList.Remove(this);
        base.AutoDestroy();
        */
    }

    public void AddInpWPs(int numInp) {
        Waypoint newInp;
        StraightLink sL;
        for (int ii = 0; ii < numInp; ii++) {
            newInp = Items.NewWaypoint(true, "I");
            AddWaypoint(newInp, new Vector3(spacing * (-(float)numInp / 2f + ii + .5f), 0f, -varD1 - 2f * Settings.globalScale), "I");

            sL = Items.NewStraightLink(routingWPs[0], newInp, transform);
            internalLinks.Add(sL);
            newInp.myReceiveLink = sL;

        }
        totalInp--;
    }

    // ANIMATION Functions; 
    protected override void Exploder(float lerp) {
        // override base so as not to move Routing WPs;
        foreach (Waypoint inpWP in inputWPs) {
            if (exp)
                inpWP.MoveTo(Vector3.Lerp(inpWP.transform.localPosition, inpWP.homePos, lerp));
            else
                inpWP.MoveTo(Vector3.Lerp(inpWP.transform.localPosition, Vector3.zero, lerp));
        }

        if (exp) {
            routingWPs[0].MoveTo(routingWPs[0].homePos);
            if (routingWPs[1].myTip)
                routingWPs[1].MoveTo(new Vector3(transform.InverseTransformPoint(routingWPs[1].myTip.transform.position).x, 0f, -varD1 * .5f));

        }
        else {
            // if (selfInd < 0)
            //     selfInd = GetIOFunct().parentFunctCont.GetBrackCallInd(this) + 1; // only set once;
            float spc = -1f * Settings.globalScale;
            float xV = -1f;
            float zV = 1f;
            float selfInd;
            if (!routingWPs[1].escUp) {
                xV = 1f;
                selfInd = routingWPs[1].intInd - 1;
                routingWPs[1].MoveTo(Vector3.Lerp(routingWPs[1].transform.localPosition, new Vector3(spc * selfInd * xV, 0f, spc * selfInd * zV), lerp));
            }
            else {
                selfInd = routingWPs[1].extInd;
                routingWPs[1].MoveTo(Vector3.Lerp(routingWPs[1].transform.localPosition, new Vector3(10f * Settings.globalScale - spc * selfInd * zV, 0f, spc * selfInd * zV), lerp));
            }
            routingWPs[0].MoveTo(Vector3.Lerp(routingWPs[0].transform.localPosition, new Vector3(spc * selfInd * xV, 0f, spc * selfInd * zV), lerp));
        }
    }

    IEnumerator DelaySwitch(int passCD) {
        // wait;
        for (int ii = passCD; ii > 0; ii--)
            yield return new WaitForFixedUpdate();

        // on complete;
        StartCoroutine(Switch(Settings.realCountDown));

    }

    IEnumerator Switch(int passCD) {
        // animate;
        Quaternion final = Quaternion.Euler(new Vector3(0f, spinRot, 0f));
        for (int ii = passCD; ii > 0; ii--) {
            spinner.transform.localRotation = Quaternion.Lerp(spinner.transform.localRotation, final, (float)(passCD - ii) / passCD);
            yield return new WaitForFixedUpdate();
        }

        // on complete;
        spinner.transform.localRotation = final;

    }

}

