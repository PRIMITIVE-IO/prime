using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class CallFunct : Function {

    // Persistent Objects;
    // External;
    public FunctCont receiver; // IO;
    Polygon spinner;
    Link receiveLink; // return link from receiver IO;
    List<Link> sendLinks = new List<Link>(); // links to receiver IO;
    Waypoint escapeWP; // WP at edge of Public membrane;
    public Waypoint conduitWP; // WP between this OBJ and other OBJ at Pub mem radius;
    public List<Waypoint> routeSeq = new List<Waypoint>(); // route of WPs from call -> IO;
    public List<Link> routeLinks = new List<Link>();

    // state vars;
    bool sent = false;
    bool established = false;
    bool reqUpd = false;

    // calibration vars;
    float varD1 = Settings.varD1 * 2f / 3f;

    // INIT Functions;
    void Awake() {
        // add ret waypoint;
        AddWaypoint(Items.NewWaypoint(true, "U"), Vector3.zero, "U"); // point for return Var;
        returnWP.SetToReceive(0);

        // add mid routing wp;
        Waypoint midWP = Items.NewWaypoint(false, "O");
        AddWaypoint(midWP, new Vector3(0f, 0f, -varD1 * .5f), "O");
        midWP.transform.Rotate(Vector3.up, 90f);

        // add side routing wp;
        Waypoint sideWP = Items.NewWaypoint(false, "O");
        sideWP.bundleRoutes = true;
        AddWaypoint(sideWP, new Vector3(varD1, 0f, -varD1 * .5f), "O");
    }

    public override void DrawBase() {
        // draw circle ();
        Polygon circ = Items.NewPoly();
        circ.DrawCirc(varD1 * .5f, 1f);
        circ.transform.parent = transform;
        backModels.Add(circ.rend);
        circ.transform.Translate(Vector3.back * varD1 * .5f);

        // draw ring ();
        Polygon ring = Items.NewPoly();
        if (baseF) {
            ring.DrawRing(varD1 * .5f + LW, varD1 * .5f, 1f);
        }
        else {
            Vector3[] ptCirc = new Vector3[36];
            for (int ii = 0; ii < 36; ii++) {
                ptCirc[ii] = new Vector3(varD1 * .5f * Mathf.Sin(2f * ii * Mathf.PI / 36), 0f, varD1 * .5f * Mathf.Cos(2f * ii * Mathf.PI / 36));
            }
            ring.DrawTube(ptCirc, LW * .5f, true);
        }
        ring.transform.parent = transform;
        ring.transform.Translate(Vector3.back * varD1 * .5f);
        outlineModels.Add(ring.rend);
    }

    public override void DrawMachinery() {
        // small dot at middle .;
        // );
        spinner = Items.NewPoly();
        spinner.DrawCirc(varD1 * .5f, .25f);
        spinner.transform.parent = transform;
        spinner.transform.localPosition = new Vector3(0f, .5f, -varD1 * .5f);
        spinner.transform.Rotate(Vector3.up, 90f);

        machineModels.Add(spinner.rend);

        base.DrawMachinery();
        label.transform.parent.transform.localPosition = new Vector3(varD1 * .5f + .5f, 0f, -varD1 * .5f - 1f);
    }

    // ACTION Functions;
    public void PreLinkTo(FunctCont passReceiver) {
        // link this to receiver FunctionContain's IO and create route;
        receiver = passReceiver;
        receiver.ioFunct.CallerList.Add(this);

        // Receive Link;
        receiveLink = Items.NewLink(baseF);
        receiveLink.transform.parent = transform;
        routeLinks.Add(receiveLink);
        receiveLink.myCaller = this;

        // Send Link(s);
        IOFunct recIO = receiver.ioFunct;
        Vector3 mtPos;
        Link sendLink;
        Waypoint newWP;
        float wpSpacer = 3f;

        // create inputs of size numInputs in receiver IOFunct;
        int count = 0;
        foreach (Waypoint wp in recIO.inputWPs) {
            if (count > 0) {
                mtPos = new Vector3(0f, 0f, -varD1 - wpSpacer * recIO.inputWPs.IndexOf(wp));
                newWP = Items.NewWaypoint(true, wp.labelText.Text.ToString());
                AddWaypoint(newWP, mtPos, "I");
                newWP.Show(true, !baseF, false);

                sendLink = Items.NewLink(baseF);
                sendLink.transform.parent = transform;
                sendLinks.Add(sendLink);
                routeLinks.Add(sendLink);
                sendLink.myCaller = this;
            }
            count++;
        }

        if (name != "SYSIO") {
            // create routes to receiver IO;
            OBJ parentOBJ = GetIOFunct().parentFunctCont.parentObj;
            if (GetIOFunct().parentFunctCont.parentMem == receiver.parentMem || parentOBJ != receiver.parentObj) {
                // this Call links to other IO in same mem or to other external IO on other OBJ;
                bool newCondWP = true;
                Transform pairTrans = receiver.transform;
                if (parentOBJ != receiver.parentObj) {
                    // External Link to other IO on other OBJ;
                    foreach (Waypoint condWP in parentOBJ.pubMem.condWPs) {
                        if (condWP.myObj != receiver.parentObj) {
                            newCondWP = false; // OBJ already has conduit WP to other OBJ;
                        }
                    }
                    if (newCondWP) {
                        conduitWP = parentOBJ.pubMem.AddConduitWP(receiver.parentObj, true); // create conduit WP to other OBJ;
                    }
                    routeSeq.Insert(0, conduitWP.pairCond);
                    routeSeq.Insert(0, conduitWP);
                    pairTrans = conduitWP.transform;
                    conduitWP.pairCond.pairMemTrans = receiver.transform;
                }

                if (!escapeWP) {
                    // create escape route WP;
                    escapeWP = Items.NewWaypoint(false, "Escape" + name.ToString());
                    escapeWP.bundleRoutes = true;
                    escapeWP.myFunct = this;
                    escapeWP.parentMem = GetIOFunct().parentFunctCont.parentObj.pubMem;
                    escapeWP.transform.parent = escapeWP.parentMem.transform;
                    GetIOFunct().parentFunctCont.parentObj.pubMem.escWPs.Add(escapeWP);
                }
                routeSeq.Insert(0, escapeWP);

                escapeWP.pairMemTrans = pairTrans;
                if (conduitWP) {
                    conduitWP.pairMemTrans = escapeWP.transform;
                }
            }
            else {
                // create internal route;


            }
        }
        else {
            // for SISIO -> create echo WP on other OBJ (only once);
            if (!conduitWP) {
                conduitWP = receiver.parentObj.pubMem.AddConduitWP(null, false);
                conduitWP.pairCond = conduitWP;
            }
            conduitWP.pairMemTrans = receiver.transform;
            routeSeq.Insert(0, conduitWP);
        }
    }

    public void EstablishLink() {
        established = true;

        // Link receiveLink;
        receiveLink.LinkAB(receiver.ioFunct, receiver.ioFunct.returnWP, this, returnWP);
        foreach (Waypoint rouWP in routingWPs) {
            receiveLink.AddWaypoint(rouWP, 1); // add route WPs inside of Caller (in reverse);
        }

        // Link sendLink(s);
        IOFunct recIO = receiver.ioFunct;
        int count = 0;
        foreach (Link sendLink in sendLinks) {
            sendLink.LinkAB(this, inputWPs[count], recIO, recIO.inputWPs[count+1]);
            foreach (Waypoint rouWP in routingWPs) {
                sendLink.AddWaypoint(rouWP, sendLink.waypoints.Count - 1); // add route WPs inside of Caller;
            }
            count++;
        }

        // add RouteSeq WPs;
        foreach (Waypoint rtWP in routeSeq) {
            receiveLink.AddWaypoint(rtWP, 1);
            foreach (Link sendLink2 in sendLinks) {
                sendLink2.AddWaypoint(rtWP, sendLink2.waypoints.Count - 1);
            }
            rtWP.updMyRoute = true;
        }

        // blink all...not working...probably getting overwritten by SendAB()'s;
        receiveLink.Blink(Settings.countDown);
        foreach (Link link3 in sendLinks) {
            link3.Blink(Settings.countDown);
        }

        reqUpd = true;
    }

    public override void Solve() {
        if (sent && name != "SYSIO") {
            // return data has arrived -> return to parent funciton;
            Return();
            return;
        }

        StartCoroutine(SetState(2, Settings.countDown));

        // Create clone of receiver FunctCont and explode;
        FunctCont myFC = receiver.Clone();
        myFC.ioFunct.returnTo = this;
        myFC.ioFunct.StartCoroutine(myFC.ioFunct.SetState(2, Settings.countDown));
        if (Settings.ExplodeSolve) {
            receiver.StartCoroutine(receiver.Explode(true, true, Settings.countDown));
        }

        // Relink to new clone of receiver;
        receiver.ioFunct.CallerList.Remove(this);
        receiver = myFC;
        EstablishLink();
        UpdateRoute();

        // send all vars to new clone of receiver;
        int count = 0;
        foreach (Link sendLink in sendLinks) {
            sendLink.StartCoroutine(sendLink.SendAB(varList[count], Settings.countDown * 6));
            count++;
        }

        // rotate switch after vars have left;
        StartCoroutine(DelaySwitch(Settings.countDown));

        // reset status of this to allow for Return;
        varList.Clear();
        totalInp = 1;
        sent = true;
        StartCoroutine(Cycle());
    }

    public override Function Clone(FunctCont cloneFuncCont) {
        CallFunct cloneCall = (CallFunct)base.Clone(cloneFuncCont);

        // link clone to base receiver;
        cloneCall.conduitWP = conduitWP;
        cloneCall.PreLinkTo(receiver);
        cloneCall.EstablishConnection(cloneCall.returnTo, cloneCall.returnToWP);

        return cloneCall;
    }

    public override void Select(bool select) {
        if (receiver) {
            if (select) {
                receiver.ioFunct.StartCoroutine(receiver.ioFunct.SetState(2, Settings.countDown / 2));
            }
            else {
                receiver.ioFunct.StartCoroutine(receiver.ioFunct.SetState(1, Settings.countDown / 2));
            }
        }
        base.Select(select);
    }

    public override IEnumerator SetState(int passState, int passCD) {
        if (established && receiveLink) {
            // also set states of linkages to receiver;
            receiveLink.StartCoroutine(receiveLink.SetState(passState, passCD));
            foreach (Link link in sendLinks) {
                StartCoroutine(link.SetState(passState, passCD));
            }
        }

        base.StartCoroutine(base.SetState(passState, passCD));
        yield break;
    }

    protected override void AutoDestroy() {
        GetIOFunct().parentFunctCont.parentMem.callFuncts.Remove(this);
        escapeWP.AutoDestroy();
        receiver.ioFunct.CallerList.Remove(this);
        foreach (Link link in routeLinks) {
            link.myCaller = null;
        }
        base.AutoDestroy();
    }

    public void LinkABbyName(string objB, string functB) {
        // Links function by findint host object by name and function by name;
        Main main = GameObject.FindGameObjectWithTag("MAIN").GetComponent<Main>();
        FunctCont findReceiver = null;
        foreach (OBJ obj in main.OBJarr) {
            if (obj.name == objB) {
                foreach (FunctCont functC in obj.pubMem.functionList) {
                    if (functC.name == functB) {
                        findReceiver = functC;
                        string callLabel = "";
                        if(obj.name != GetIOFunct().parentFunctCont.parentObj.name) {
                            callLabel += obj.name.ToString()+".";
                        }
                        label.Text = callLabel + functC.name.ToString();                        
                        label.SetState(1);
                        break;
                    }
                }
                break;
            }
        }
        if (!findReceiver) {
            return;
        }
        PreLinkTo(findReceiver);
        EstablishConnection(returnTo, returnToWP);
        EstablishLink();
    }

    // ANIMATION Functions;
    protected override void Exploder(float lerp) {
        // override base so as not to move Routing WPs;
        foreach (Waypoint inpWP in inputWPs) {
            if (exp) {
                inpWP.MoveTo(Vector3.Lerp(inpWP.transform.localPosition, inpWP.homePos, lerp));
            }
            else {
                inpWP.MoveTo(Vector3.Lerp(inpWP.transform.localPosition, Vector3.zero, lerp));
            }
        }
    }

    IEnumerator DelaySwitch(int passCD) {
        // wait;
        for (int ii = passCD; ii > 0; ii--) {
            yield return new WaitForFixedUpdate();
        }

        // on complete;
        StartCoroutine(Switch(Settings.countDown));

    }

    IEnumerator Switch(int passCD) {
        // animate;
        for (int ii = passCD; ii > 0; ii--) {
            machineModels[0].transform.localRotation = Quaternion.Lerp(machineModels[0].transform.localRotation, Quaternion.Euler(new Vector3(0f, 0f, 0f)), (float)(passCD - ii) / passCD);
            yield return new WaitForFixedUpdate();
        }

        // on complete;
        machineModels[0].transform.localRotation = Quaternion.Euler(Vector3.zero);

    }

    // REFERENCE Functions;
    int WPGap(int pN, int wpInd, int searchInd, int max) {
        // determine arc distance between two WPs in membrane;
        int diff = 0;
        int finder = wpInd;
        while (finder != searchInd) {
            finder += pN;
            diff++;
            if (finder > max && pN == 1) {
                finder = 0;
            }
            else if (finder < 0 && pN == -1) {
                finder = max;
            }
        }
        return diff;
    }

    void AddPerims(Transform trans1, Transform trans2) {
        // add perim WPs one by one on either end of route arc in membrane;
        // get indices of WP locations in parent membrane relative to its perim WPs;
        Waypoint wp1 = (Waypoint)trans1.GetComponent<Waypoint>(); // trans1 always belongs to WP (either escape or conduit);
        int wpInd1 = wp1.parentMem.UpdatePerimWP(trans1);
        int wpInd2 = wp1.parentMem.UpdatePerimWP(trans2);

        // search for fastest route between escape/conduit and conduit/function;
        int negDiff = WPGap(-1, wpInd1, wpInd2, wp1.parentMem.perimeterWPs.Count - 1);
        int posDiff = WPGap(1, wpInd1, wpInd2, wp1.parentMem.perimeterWPs.Count - 1);
        Waypoint currPerim;
        // shortest path is through pos (CW);
        int aS = 1;
        int maxC = posDiff;
        int modder = 0;
        if (posDiff > negDiff) {
            // shortest path is through sub (CCW);                    
            aS = -1;
            maxC = negDiff;
            modder = 1;
        }

        // accumulate list of perimeter WPs to be added;
        List<Waypoint> addPerims = new List<Waypoint>();
        for (int ii = 0; ii < maxC + aS; ii++) {
            if ((aS == -1 && wpInd1 - ii >= 0) || (aS == 1 && wpInd1 + ii < wp1.parentMem.perimeterWPs.Count - 1)) {
                currPerim = wp1.parentMem.perimeterWPs[wpInd1 + ii * aS]; // either increment or decrement perimWP index;
            }
            else {
                currPerim = wp1.parentMem.perimeterWPs[-aS * wp1.parentMem.perimeterWPs.Count - modder + wpInd1 + aS * ii + 1]; // edge condition...the +1 at the end works for an inexplicable reason...;
            }
            addPerims.Add(currPerim);
        }

        // remove perims that are not in addPerims;
        List<Waypoint> removal = new List<Waypoint>();
        foreach (Waypoint recWP in receiveLink.waypoints) {
            if (!addPerims.Contains(recWP) && wp1.parentMem.perimeterWPs.Contains(recWP)) {
                removal.Add(recWP);
            }
        }
        foreach (Waypoint rem in removal) {
            receiveLink.RemoveWaypoint(rem);
            foreach (Link sendLink in sendLinks) {
                sendLink.RemoveWaypoint(rem);
            }
        }

        // add perims not in waypoints to send links at start side;
        foreach (Link sendLink in sendLinks) {
            InsertPerims(addPerims, sendLink, wp1, 1);
        }

        // add perims in reverse to recieve Link also at start side;
        addPerims.Reverse();
        InsertPerims(addPerims, receiveLink, wp1, 0);
    }

    void InsertPerims(List<Waypoint> addPerims, Link passLink, Waypoint wp1, int modder) {
        // insert perimWPs that are not already in route;
        // find first and last perim WPs in current route arc;
        Waypoint lastPerim = null;
        Waypoint firstPerim = null;
        foreach (Waypoint perimWP in addPerims) {
            if (passLink.waypoints.Contains(perimWP)) {
                if (firstPerim == null) {
                    firstPerim = perimWP;
                }
                lastPerim = perimWP;
            }
        }

        // insert missing perimWPs;
        foreach (Waypoint perimWP2 in addPerims) {
            if (!passLink.waypoints.Contains(perimWP2)) {
                if (lastPerim) {
                    if (addPerims.IndexOf(perimWP2) > addPerims.IndexOf(lastPerim)) {
                        // insert perim WP at end of arc;
                        passLink.AddWaypoint(perimWP2, passLink.waypoints.IndexOf(lastPerim) + 1);
                        lastPerim = perimWP2;
                    }
                    else if (addPerims.IndexOf(perimWP2) < addPerims.IndexOf(firstPerim)) {
                        // insert perim WP at start of arc;
                        passLink.AddWaypoint(perimWP2, passLink.waypoints.IndexOf(firstPerim));
                    }
                }
                else {
                    // insert perim WP at end of arc for first time;
                    lastPerim = perimWP2;
                    passLink.AddWaypoint(perimWP2, passLink.waypoints.IndexOf(wp1) + modder);
                }
            }
        }

    }

    // UPDATE;
    public void UpdateRoute() {
        // check first if positions of esc WP or conduit WP or Function have changed -> then update;
        if (established) {
            foreach (Waypoint wp in routeSeq) {
                int checkPerim = wp.parentMem.UpdatePerimWP(wp.transform);
                if (wp.perimInd != checkPerim) {
                    // wpInd has changed -> update curve between wp and pair;
                    reqUpd = true;
                    wp.updMyRoute = true;
                    wp.perimInd = checkPerim;
                }
            }
        }
        if (reqUpd) {
            PerformRouteUpdate();
            reqUpd = false;
        }
    }

    void PerformRouteUpdate() {
        //update curve between wp and pair;
        foreach (Waypoint wp in routeSeq) {
            if (wp.updMyRoute) {
                if (wp.pairMemTrans.GetComponent<Waypoint>()) {
                    // wp to wp connection;
                    Waypoint pairWP = (Waypoint)wp.pairMemTrans.GetComponent<Waypoint>();
                    pairWP.perimInd = pairWP.parentMem.UpdatePerimWP(pairWP.transform);
                    if (routeSeq.IndexOf(pairWP) < routeSeq.IndexOf(wp)) {
                        AddPerims(pairWP.transform, wp.transform); // other curve;
                    }
                    else {
                        AddPerims(wp.transform, pairWP.transform); // this curve;
                    }
                }
                else {
                    AddPerims(wp.transform, receiver.transform); // wp to fC connection;
                }
            }
        }

        foreach (Waypoint wp2 in routeSeq) {
            wp2.updMyRoute = false;
        }

    }

}