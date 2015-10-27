using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class CallFunct : Function {

    // Persistent Objects;
    // External;
    public FunctCont receiver; // IO;   

    // Waypoints;
    public List<Waypoint> routeSeq = new List<Waypoint>(); // route of WPs from call -> IO;
    Waypoint escapeWP; // WP at edge of Public membrane;
    public Waypoint conduitWP; // WP between this OBJ and other OBJ at Pub mem radius;

    // Links;
    public List<Link> routeLinks = new List<Link>();
    Link receiveLink; // return link from receiver IO;
    List<Link> sendLinks = new List<Link>(); // links to receiver IO;

    // Internal
    Polygon spinner;
    float spinRot = 0f;
    bool intRnl = false;

    // state vars;
    bool sent = false;
    bool established = false;

    // calibration vars;
    float varD1 = Settings.varD1 * 2f / 3f;

    // INIT Functions;
    void Awake() {
        backType = 0;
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

        // internal side routing wp;
        Waypoint sideWP2 = Items.NewWaypoint(false, "O");
        sideWP.bundleRoutes = true;
        AddWaypoint(sideWP2, new Vector3(varD1, 0f, -varD1 * .5f), "O");


        // dummy iWP;
        AddWaypoint(Items.NewWaypoint(true, "I"), Vector3.zero, "I");
        inputWPs[0].gameObject.SetActive(false);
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
    void Mirror() {
        routingWPs[1].transform.localPosition = new Vector3(-varD1, 0f, -varD1 * .5f);
        spinRot = -90f;
        spinner.transform.localRotation = Quaternion.Euler(new Vector3(0f, -180f, 0f));
        label.Alignment = TTextAlignment.Right;
        label.transform.parent.transform.localPosition = new Vector3(-varD1 * .5f - .5f, 0f, -varD1 * .5f - 1f);

    }

    public void PreLinkTo(FunctCont passReceiver) {
        // link this to receiver FunctionContain's IO and create route;
        receiver = passReceiver;
        receiver.ioFunct.CallerList.Add(this);

        // Receive Link;
        receiveLink = Items.NewLink(baseF);
        receiveLink.transform.parent = transform;
        routeLinks.Add(receiveLink);
        receiveLink.sendL = false;

        // Send Link(s);
        // create inputs of size numInputs in receiver IOFunct;
        IOFunct recIO = receiver.ioFunct;
        Vector3 mtPos;
        Link sendLink;
        Waypoint newWP;
        float wpSpacer = 3f;
        int count = 0;
        foreach (Waypoint wp in recIO.inputWPs) {
            if (count > 0) {
                mtPos = new Vector3(0f, 0f, -varD1 - wpSpacer * (recIO.inputWPs.Count - 1 - recIO.inputWPs.IndexOf(wp)));
                newWP = Items.NewWaypoint(true, wp.labelText.Text.ToString());
                AddWaypoint(newWP, mtPos, "I");
                newWP.Show(true, !baseF, false);

                sendLink = Items.NewLink(baseF);
                sendLink.transform.parent = transform;
                sendLinks.Add(sendLink);
                routeLinks.Add(sendLink);
            }
            count++;
        }


        if (name != "SYSIO") {
            // create routes to receiver IO;
            OBJ parentOBJ = GetIOFunct().parentFunctCont.parentObj;
            if (GetIOFunct().parentFunctCont.parentMem == receiver.parentMem || parentOBJ != receiver.parentObj) {
                // this Call links to other IO in same mem or to other external IO on other OBJ;
                if (parentOBJ != receiver.parentObj) {
                    // External Link to other IO on other OBJ;
                    foreach (Waypoint condWP in parentOBJ.pubMem.condWPs) {
                        if (condWP.myObj == receiver.parentObj) {
                            conduitWP = condWP;
                            break;
                        }
                    }

                    routeSeq.Insert(0, conduitWP.pairCond);
                    routeSeq.Insert(0, conduitWP);

                }

                // create escape route WP;
                escapeWP = Items.NewWaypoint(false, "Escape" + name.ToString());
                escapeWP.bundleRoutes = true;
                escapeWP.myFunct = this;
                escapeWP.parentMem = GetIOFunct().parentFunctCont.parentMem;
                escapeWP.transform.parent = escapeWP.parentMem.transform;
                GetIOFunct().parentFunctCont.parentMem.escWPs.Add(escapeWP);
                escapeWP.centObj = parentOBJ;
                escapeWP.bendFor = true;
                if (GetIOFunct().transform.InverseTransformPoint(transform.position).x < 0f) {
                    Mirror();
                }
                routeSeq.Insert(0, escapeWP);

            }
            else {
                // create internal route;
                intRnl = true;
                // create escape route WP;
                escapeWP = Items.NewWaypoint(false, "Escape" + name.ToString());
                escapeWP.bundleRoutes = true;
                escapeWP.myFunct = this;
                if (GetIOFunct().parentFunctCont.parentMem == GetIOFunct().parentFunctCont.parentObj.pubMem) {
                    escapeWP.parentMem = GetIOFunct().parentFunctCont.parentObj.privMem;
                    GetIOFunct().parentFunctCont.parentObj.privMem.escWPs.Add(escapeWP);
                }
                else {
                    escapeWP.parentMem = GetIOFunct().parentFunctCont.parentObj.pubMem;
                    GetIOFunct().parentFunctCont.parentObj.pubMem.escWPs.Add(escapeWP);
                }
                escapeWP.transform.parent = escapeWP.parentMem.transform;
                escapeWP.centObj = parentOBJ;
                escapeWP.bendFor = true;
                escapeWP.escUp = false;

                routeSeq.Insert(0, escapeWP);
            }
        }
        else {
            // for SISIO -> create echo WP on other OBJ (only once);
            if (!conduitWP) {
                conduitWP = receiver.parentObj.pubMem.AddConduitWP(null, false);
                conduitWP.pairCond = conduitWP;
                conduitWP.centObj = receiver.parentObj;
                conduitWP.bendFor = true;
            }
            routeSeq.Insert(0, conduitWP);
        }

        // connect end of sequence with closest IO entry point;
        if (Vector3.Distance(routeSeq[routeSeq.Count - 1].transform.position, receiver.ioFunct.routingWPs[0].transform.position) < Vector3.Distance(routeSeq[routeSeq.Count - 1].transform.position, receiver.ioFunct.routingWPs[1].transform.position)) {
            routeSeq.Add(receiver.ioFunct.routingWPs[0]);
        }
        else {
            routeSeq.Add(receiver.ioFunct.routingWPs[1]);
        }

    }

    public void EstablishLink() {
        established = true;

        // Link receiveLink;
        receiveLink.LinkAB(receiver.ioFunct, receiver.ioFunct.returnWP, this, returnWP);

        receiveLink.AddWaypoint(routingWPs[0], 1); // add route WPs inside of Caller (in reverse);
        if (!intRnl) {
            receiveLink.AddWaypoint(routingWPs[1], 1);
                }
        else {
            receiveLink.AddWaypoint(routingWPs[2], 1);
        }

        // Link sendLink(s);
        IOFunct recIO = receiver.ioFunct;
        int count = 0;
        foreach (Link sendLink in sendLinks) {
            sendLink.LinkAB(this, inputWPs[count], recIO, recIO.inputWPs[count + 1]);

            sendLink.AddWaypoint(routingWPs[0], sendLink.waypoints.Count - 1); // add route WPs inside of Caller;
            if (!intRnl) {
                sendLink.AddWaypoint(routingWPs[1], sendLink.waypoints.Count - 1);
            }
            else {
                sendLink.AddWaypoint(routingWPs[2], sendLink.waypoints.Count - 1);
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
            receiver.Explode(true, true, Settings.countDown,false);
        }

        // Relink to new clone of receiver;
        receiver.ioFunct.CallerList.Remove(this);
        receiver = myFC;
        EstablishLink();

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

    public override void AutoDestroy() {
        GetIOFunct().parentFunctCont.parentMem.callFuncts.Remove(this);
        escapeWP.AutoDestroy();
        receiver.ioFunct.CallerList.Remove(this);
        base.AutoDestroy();
    }

    public void LinkABbyName(string objB, string functB) {
        // Links function by findint host object by name and function by name;
        FunctCont findReceiver = null;
        if (GetIOFunct().parentFunctCont.parentObj.name == objB) {
            foreach (FunctCont functC in GetIOFunct().parentFunctCont.parentObj.pubMem.functionList) {
                if (functC.name == functB) {
                    findReceiver = functC;
                    string callLabel = "";
                    label.Text = callLabel + functC.name.ToString();
                    label.SetState(1);
                    break;
                }
            }
            foreach (FunctCont functC in GetIOFunct().parentFunctCont.parentObj.privMem.functionList) {
                if (functC.name == functB) {
                    findReceiver = functC;
                    string callLabel = "";
                    label.Text = callLabel + functC.name.ToString();
                    label.SetState(1);
                    break;
                }
            }
        }
        else {
            Main main = GameObject.FindGameObjectWithTag("MAIN").GetComponent<Main>();
            foreach (OBJ obj in main.OBJarr) {
                if (obj.name == objB) {
                    foreach (FunctCont functC in obj.pubMem.functionList) {
                        if (functC.name == functB) {
                            findReceiver = functC;
                            string callLabel = "";
                            if (obj.name != GetIOFunct().parentFunctCont.parentObj.name) {
                                callLabel += obj.name.ToString() + ".";
                            }
                            label.Text = callLabel + functC.name.ToString();
                            label.SetState(1);
                            break;
                        }
                    }
                    break;
                }
            }
        }

        if (!findReceiver) {
            return;
        }
        PreLinkTo(findReceiver);
        EstablishLink();
    }

    public Waypoint AddInpWP() {
        Waypoint newInp = Items.NewWaypoint(true, "I");
        AddWaypoint(newInp, new Vector3(0f, 0f, -varD1 - 2f * inputWPs.Count), "I");
        return newInp;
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

        if (exp) {
            routingWPs[2].MoveTo(Vector3.Lerp(routingWPs[2].transform.localPosition, routingWPs[2].homePos, lerp));
        }
        else {
            routingWPs[2].MoveTo(Vector3.Lerp(routingWPs[2].transform.localPosition, new Vector3(0f,0f,-varD1*.5f), lerp));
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
        Quaternion final = Quaternion.Euler(new Vector3(0f, spinRot, 0f));
        for (int ii = passCD; ii > 0; ii--) {
            spinner.transform.localRotation = Quaternion.Lerp(spinner.transform.localRotation, final, (float)(passCD - ii) / passCD);
            yield return new WaitForFixedUpdate();
        }

        // on complete;
        spinner.transform.localRotation = final;

    }

}