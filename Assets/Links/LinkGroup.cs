using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using UnityEngine;
//note: needs to extend graphical controller but ignores game object
public class LinkGroup : GraphicalController {

    // Persistent objects;
    public List<Waypoint> routeSeq = new List<Waypoint>();
    public List<Link> links = new List<Link>();
    List<LinkGroup> afterSplit = new List<LinkGroup>();

    CallFunct caller;
    FunctCont receiver;
    public FunctCont parentFunctC;
    OBJ parentOBJ;

    Waypoint escapeWP;
    Waypoint privCond;
    Waypoint pubCond;
    bool leftSide;
    bool recursive = false;

    // state variables
    bool enterLeft = true;
    public bool drawn = false;
    bool update = false;

    // Calibration vars;
    float speedFactor = 50f;

    // GET Functions;
    public ReadOnlyCollection<Waypoint> RouteSeq
    {
        get { return routeSeq.AsReadOnly(); }
    }

    public ReadOnlyCollection<Link> Links
    {
        get { return links.AsReadOnly(); }
    }

    // ACTION Functions;
    public void LinkCallToIO(CallFunct passCaller, FunctCont passReceiver) {
        caller = passCaller;
        receiver = passReceiver;

        receiver.parentObj.extLinkGs.Add(this);
        caller.receiver = receiver;
        parentFunctC = caller.GetIOFunct().parentFunctCont;

        Add(caller.routingWPs[0]);

        if (parentFunctC.name != "SYSIO") {
            // not SysIO;
            // add linkG to Obj update list;
            parentOBJ = parentFunctC.parentObj;
            parentOBJ.extLinkGs.Add(this);

            // set up ordination;
            bool intRnl = false; // goes out;
            if (!(parentOBJ != receiver.parentObj || parentFunctC.parentMem == receiver.parentMem) && parentFunctC.parentMem.pub)
                intRnl = true; // drops from pub to priv;       

            if (parentFunctC == receiver)
                recursive = true;

            // set up Caller;
            caller.intRnl = intRnl;
            if (recursive)
                caller.selfInd = 0;
            caller.recursive = recursive;
            caller.routingWPs[0].recursive = recursive;
            caller.routingWPs[1].recursive = recursive;

            // add Call internal routing WPs to linkG;   
            Waypoint rouWP;
            if (intRnl)
                rouWP = caller.routingWPs[2]; // drops from pub to priv;
            else
                rouWP = caller.routingWPs[1]; //escapes out;
            Add(rouWP);

            // create escapeWP and add to membrane;
            escapeWP = Items.NewWaypoint(false, "Escape" + parentFunctC.name.ToString());
            parentFunctC.parentMem.escWPs.Add(escapeWP);
            escapeWP.parentMem = parentFunctC.parentMem;
            escapeWP.centObj = parentFunctC.parentObj;
            escapeWP.myEscPair = rouWP;
            escapeWP.recursive = recursive;
            escapeWP.escUp = !intRnl;
            if (!intRnl) {
                escapeWP.transform.parent = parentFunctC.parentMem.transform;
                if (!recursive)
                    parentFunctC.parentMem.AddEscWP(escapeWP);
            }
            else {
                escapeWP.transform.parent = parentOBJ.privMem.transform;
                parentOBJ.privMem.AddEscWP(escapeWP);
            }

            Add(escapeWP);
            parentFunctC.parentMem.StartCoroutine(parentFunctC.parentMem.Fan(0));

            if (!parentFunctC.parentMem.pub && parentFunctC.parentMem != receiver.parentMem) {
                // private to public -> link through privPub conduits;
                parentFunctC.parentMem.privPubLinkGs.Add(this);
                Waypoint intMemLWP = parentFunctC.parentMem.intMemLWP;
                Waypoint intMemRWP = parentFunctC.parentMem.intMemRWP;
                if (Vector3.Distance(escapeWP.transform.position, intMemLWP.transform.position) < Vector3.Distance(escapeWP.transform.position, intMemRWP.transform.position)) {
                    privCond = intMemLWP;
                    pubCond = parentFunctC.parentObj.pubMem.intMemLWP;
                    AddCirc(intMemLWP, parentOBJ);

                    routeSeq.Add(parentFunctC.parentObj.pubMem.intMemLWP);
                    links.Add(parentFunctC.parentMem.intMemLinkL);
                    parentFunctC.parentMem.intMemLinkL.AddToLinkG(this, false);

                    leftSide = true;
                }
                else {
                    privCond = intMemRWP;
                    pubCond = parentFunctC.parentObj.pubMem.intMemRWP;
                    AddCirc(intMemRWP, parentOBJ);

                    routeSeq.Add(parentFunctC.parentObj.pubMem.intMemRWP);
                    links.Add(parentFunctC.parentMem.intMemLinkR);
                    parentFunctC.parentMem.intMemLinkR.AddToLinkG(this, false);

                    leftSide = false;
                }
            }

            if (!intRnl) {
                // Call links receiver other IO in same mem or receiver other external IO on other OBJ;   
                if (parentOBJ != receiver.parentObj) {
                    // External -> find corresponding conduit WP;                    
                    foreach (Waypoint intObWP in parentOBJ.pubMem.intObWPs)
                        if (intObWP.myObj == receiver.parentObj) {
                            caller.intObWP = intObWP;
                            break;
                        }

                    // Add curve to intObWP / then line to pair intObWP;
                    AddCirc(caller.intObWP, parentOBJ);

                    routeSeq.Add(caller.intObWP.pairCond);
                    links.Add(caller.intObWP.myIntObjLink);
                    caller.intObWP.myIntObjLink.AddToLinkG(this, false);


                }
            }

            if (caller.GetIOFunct().transform.InverseTransformPoint(caller.transform.position).x < -.5f)
                caller.Mirror();

            if (!recursive) {
                // bracket common links together;
                List<List<CallFunct>> searchList;
                if (intRnl)
                    searchList = parentFunctC.intCallList;
                else
                    searchList = parentFunctC.extCallList;
                bool newAdd = true;
                foreach (List<CallFunct> brackCall in searchList)
                    if (newAdd) {
                        foreach (CallFunct callF in brackCall)
                            if (callF.receiver)
                                if (callF.receiver == receiver) {
                                    brackCall.Add(caller);
                                    newAdd = false;
                                    break;
                                }
                    }
                    else
                        break;

                if (newAdd) {
                    List<CallFunct> brackCall = new List<CallFunct>();
                    brackCall.Add(caller);
                    searchList.Add(brackCall);
                }
            }

        }
        else {
            // SYSIO;
            // find SysIO cond to obj cond and add;
            int cw = 0;
            for (int i = 1; i < receiver.parentObj.pubMem.intObWPs.Count; ++i) {
                Waypoint intObWP = receiver.parentObj.pubMem.intObWPs[i];
                if (Vector3.Distance(intObWP.transform.position, caller.routingWPs[0].transform.position) < Vector3.Distance(receiver.parentObj.pubMem.intObWPs[cw].transform.position, caller.routingWPs[0].transform.position))
                    cw = i;
            }
            Add(receiver.parentObj.pubMem.intObWPs[cw]);
        }

        // add route end and update;
        int mod1 = 0;
        if (!recursive)
            mod1 = 1;
        AddCirc(receiver.ioFunct.routingWPs[2 + mod1 * 2], receiver.parentObj);

        if (!recursive)
            AddLink(receiver.ioFunct.entryLinkL3, true);

        AddLink(receiver.ioFunct.entryLinkL2, true);
        AddLink(receiver.ioFunct.entryLinkL, true);
        links[links.Count - 3 - mod1].GetComponent<CircleLink>().myUpdateLG = this;
        UpdateRouteEnd();

    }

    public void LinkCallToVal(CallFunct cf, HoldFunct vd) {
        Add(vd.returnWP);
        
        // go to nucleus;

        Membrane parentMem = cf.GetIOFunct().parentFunctCont.parentMem;
        Waypoint newEsc = Items.NewWaypoint(false, "escVar");
        newEsc.escUp = false;
        newEsc.toNuc = true;
        newEsc.transform.parent = parentMem.transform;
        parentMem.escWPs.Add(newEsc);
        newEsc.myEscPair = cf.returnWP;
        AddCirc(newEsc, parentMem.parentObj);
        links[links.Count - 1].GetComponent<CircleLink>().tailOut = false;

        Add(cf.returnWP);

    }

    public override IEnumerator GraphicalError() {
#warning seems unsafe
        var a = transform.parent.GetComponent<GraphicalController>();
        if (a)
            yield return StartCoroutine(a.GraphicalError());
    }

    public override IEnumerator GraphicalSolve(params int[] values) {
        foreach (var link in Links) {
            link.SmartClone();
            link.StartCoroutine(link.SetState(2, 0));
        }

        foreach (var link in Links)
            yield return link.StartCoroutine(link.SendAB(true, (int)(link.GetLength() * Settings.realCountDown / speedFactor), (values != null && values.Length > 0) ? values[0] : 0));

        for (int g = 0; g < afterSplit.Count - 1; ++g) {
            afterSplit[g].StartCoroutine(afterSplit[g].GraphicalSolve(1));
        }
        if (afterSplit.Count > 0)
            yield return afterSplit[afterSplit.Count - 1].StartCoroutine(afterSplit[afterSplit.Count - 1].GraphicalSolve(1));
    }

    public override IEnumerator GraphicalReturn(params int[] values) {
        foreach (var link in Links) {
            link.SmartClone();
            link.StartCoroutine(link.SetState(2, 0));
        }

        for (int i = Links.Count - 1; i >= 0; --i)
            yield return Links[i].StartCoroutine(Links[i].SendAB(false, (int)(Links[i].GetLength() * Settings.realCountDown / speedFactor), (values != null && values.Length > 0) ? values[0] : 0));

        for (int g = 0; g < afterSplit.Count - 1; ++g) {
            afterSplit[g].StartCoroutine(afterSplit[g].GraphicalReturn(1));
        }
        if (afterSplit.Count > 0)
            yield return afterSplit[afterSplit.Count - 1].StartCoroutine(afterSplit[afterSplit.Count - 1].GraphicalReturn(1));

    }

    public override IEnumerator GraphicalInstantSolve() {
        yield return null;
    }

    public override IEnumerator GraphicalInstantReturn() {
        yield return null;
    }

    public void Add(Waypoint wp) {
        routeSeq.Add(wp);
        if (routeSeq.Count > 1)
            links.Add(Items.NewStraightLink(routeSeq[routeSeq.Count - 2], routeSeq[routeSeq.Count - 1], transform));
    }

    public void AddLink(Link link, bool thin) {
        routeSeq.Add(link.To);
        links.Add(link);
        link.AddToLinkG(this, thin);
    }

    public void Insert(Waypoint wp, int ind) {
        routeSeq.Insert(ind, wp);
        if (routeSeq.Count > 1) {
            links.Insert(ind - 1, Items.NewStraightLink(routeSeq[ind - 1], routeSeq[ind], transform));
            if (ind < links.Count)
                links[ind].From = wp;
        }
    }

    public void AddCirc(Waypoint wp, OBJ center) {
        routeSeq.Add(wp);
        if (routeSeq.Count == 1)
            throw new System.Exception();

        links.Add(Items.NewCircleLink(routeSeq[routeSeq.Count - 2], routeSeq[routeSeq.Count - 1], center, transform));
    }

    public void AddSubPath(string n, params Waypoint[] wps) {
        if (wps.Length < 2)
            throw new NotImplementedException();
        GameObject go = new GameObject();
        go.name = n;
        go.transform.parent = transform;
        go.transform.parent.name = n;
        LinkGroup lg = go.AddComponent<LinkGroup>();
        foreach (Waypoint wp in wps)
            lg.Add(wp);

        afterSplit.Add(lg);
    }

    public IEnumerator SetState(int state, int cd) {
        foreach (Link l in Links)
            l.StartCoroutine(l.SetState(state, cd));

        foreach (LinkGroup g in afterSplit) {
            g.StartCoroutine(g.UpdateLinks());
        }

        yield return null;
    }

    public void Show(bool passShow) {
        shown = passShow;
        foreach (Link l in links) {
            l.gameObject.SetActive(shown);
        }
    }

    // UPDATE Functions;
    public IEnumerator UpdateLinks() {
        if (update)
            yield break;

        update = true;
        yield return null;
        foreach (Link l in Links)
            if (l.gameObject.activeInHierarchy)
                l.StartCoroutine(l.UpdateLink(false));

        update = false;
    }

    public void UpdateRouteEnd() {
        if (!drawn)
            return;

        // connect end of sequence with closest IO entry point;
        int mod = 0;
        if (!recursive)
            mod = 1;
        if (routeSeq.Count > 3 + mod) {
            Vector3 test = routeSeq[routeSeq.Count - 4 - mod].transform.position;
            float d1 = Vector3.Distance(test, receiver.ioFunct.routingWPs[2 + mod * 2].transform.position);
            float d2 = Vector3.Distance(test, receiver.ioFunct.routingWPs[3 + mod * 2].transform.position);

            if ((d1 < d2 && !enterLeft) || (d1 >= d2 && enterLeft)) {
                // swap end waypoints to link to other IO rouWP;
                enterLeft = !enterLeft;

                if (enterLeft) {
                    receiver.ioFunct.entryLinkR.RemoveLinkG(this);
                    receiver.ioFunct.entryLinkR2.RemoveLinkG(this);
                    links[links.Count - 3 - mod].To = receiver.ioFunct.routingWPs[2 + mod * 2];
                    if (!recursive) {
                        receiver.ioFunct.entryLinkR3.RemoveLinkG(this);
                        links[links.Count - 3] = receiver.ioFunct.entryLinkL3;
                        receiver.ioFunct.entryLinkL3.AddToLinkG(this, true);
                    }
                    links[links.Count - 2] = receiver.ioFunct.entryLinkL2;
                    links[links.Count - 1] = receiver.ioFunct.entryLinkL;
                    receiver.ioFunct.entryLinkL2.AddToLinkG(this, true);
                    receiver.ioFunct.entryLinkL.AddToLinkG(this, true);
                }
                else {
                    receiver.ioFunct.entryLinkL.RemoveLinkG(this);
                    receiver.ioFunct.entryLinkL2.RemoveLinkG(this);
                    links[links.Count - 3 - mod].To = receiver.ioFunct.routingWPs[3 + mod * 2];
                    if (!recursive) {
                        receiver.ioFunct.entryLinkL3.RemoveLinkG(this);
                        links[links.Count - 3] = receiver.ioFunct.entryLinkR3;
                        receiver.ioFunct.entryLinkR3.AddToLinkG(this, true);
                    }
                    links[links.Count - 2] = receiver.ioFunct.entryLinkR2;
                    links[links.Count - 1] = receiver.ioFunct.entryLinkR;
                    receiver.ioFunct.entryLinkR2.AddToLinkG(this, true);
                    receiver.ioFunct.entryLinkR.AddToLinkG(this, true);
                }
                routeSeq[routeSeq.Count - 3 - mod] = links[links.Count - 2 - mod].From;
                links[links.Count - 3 - mod].StartCoroutine(links[links.Count - 3 - mod].UpdateLink(false));
            }
        }
    }

    public void UpdatePrivPubCond() {
        if (Vector3.Distance(escapeWP.transform.position, parentFunctC.parentMem.intMemLWP.transform.position) < Vector3.Distance(escapeWP.transform.position, parentFunctC.parentMem.intMemRWP.transform.position)) {
            if (!leftSide) {
                privCond = CondLoop(privCond, true, true);
                pubCond = CondLoop(pubCond, true, false);
                leftSide = true;
                StartCoroutine(UpdateLinks());
            }
        }
        else {
            if (leftSide) {
                privCond = CondLoop(privCond, false, true);
                pubCond = CondLoop(pubCond, false, false);
                leftSide = false;
                StartCoroutine(UpdateLinks());
            }
        }
    }

    Waypoint CondLoop(Waypoint testWP, bool left, bool priv) {
        foreach (Waypoint wp in routeSeq) {
            if (wp == testWP) {
                if (left && priv)
                    testWP = parentFunctC.parentMem.intMemLWP;
                else if (!left && priv)
                    testWP = parentFunctC.parentMem.intMemRWP;
                else if (left && !priv)
                    testWP = parentFunctC.parentObj.pubMem.intMemLWP;
                else
                    testWP = parentFunctC.parentObj.pubMem.intMemRWP;
                int ind = routeSeq.IndexOf(wp);
                if (left && priv)
                    links[ind - 1] = parentFunctC.parentObj.privMem.intMemLinkL;
                else if (!left && priv)
                    links[ind - 1] = parentFunctC.parentObj.privMem.intMemLinkR;
                if (priv)
                    routeSeq[ind] = testWP;
                break;
            }
        }
        return testWP;
    }

}