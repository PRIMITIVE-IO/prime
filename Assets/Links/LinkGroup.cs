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

        if (parentFunctC.name != "SYSIO") {
            // not SysIO;
            parentFunctC.parentObj.extLinkGs.Add(this);
            if (parentFunctC == receiver) {
                caller.selfInd = 0;
                caller.recursive = true;
                caller.routingWPs[0].recursive = true;
                caller.routingWPs[1].recursive = true;
            }

            // add Call internal routing WPs;
            parentOBJ = parentFunctC.parentObj;
            Add(caller.routingWPs[0]);
            Waypoint rouWP;
            if (!(parentOBJ != receiver.parentObj || parentFunctC.parentMem == receiver.parentMem) && parentFunctC.parentMem.pub)
                rouWP = caller.routingWPs[2]; // drops from pub to priv;
            else
                rouWP = caller.routingWPs[1]; //escapes out;
            Add(rouWP);

            // create escapeWP;
            escapeWP = Items.NewWaypoint(false, "Escape" + parentFunctC.name.ToString());
            escapeWP.transform.parent = parentFunctC.parentMem.transform;
            parentFunctC.parentMem.escWPs.Add(escapeWP);
            escapeWP.parentMem = parentFunctC.parentMem;
            escapeWP.centObj = parentFunctC.parentObj;
            escapeWP.myEscPair = rouWP;
            Add(escapeWP);
            parentFunctC.parentMem.StartCoroutine(parentFunctC.parentMem.Fan(0));

            if (!parentFunctC.parentMem.pub && parentFunctC.parentMem != receiver.parentMem) {
                // private to public;
                parentFunctC.parentMem.privPubLinkGs.Add(this);
                Waypoint memCondLeft = parentFunctC.parentMem.memCondLeft;
                Waypoint memCondRight = parentFunctC.parentMem.memCondRight;
                if (Vector3.Distance(escapeWP.transform.position, memCondLeft.transform.position) < Vector3.Distance(escapeWP.transform.position, memCondRight.transform.position)) {
                    privCond = memCondLeft;
                    pubCond = parentFunctC.parentObj.pubMem.memCondLeft;
                    AddCirc(memCondLeft, parentOBJ);
                    Add(parentFunctC.parentObj.pubMem.memCondLeft);
                    leftSide = true;
                }
                else {
                    privCond = memCondRight;
                    pubCond = parentFunctC.parentObj.pubMem.memCondRight;
                    AddCirc(memCondRight, parentOBJ);
                    Add(parentFunctC.parentObj.pubMem.memCondRight);
                    leftSide = false;
                }

            }

            if (parentOBJ != receiver.parentObj || parentFunctC.parentMem == receiver.parentMem) {
                // Call links receiver other IO in same mem or receiver other external IO on other OBJ;   
                if (parentFunctC == receiver)
                    escapeWP.recursive = true;

                if (parentOBJ != receiver.parentObj) {
                    // External -> find corresponding conduit WP;
                    foreach (Waypoint condWP in parentOBJ.pubMem.condWPs)
                        if (condWP.myObj == receiver.parentObj) {
                            caller.conduitWP = condWP;
                            break;
                        }

                    // Add curves;
                    AddCirc(caller.conduitWP, parentOBJ);
                    Add(caller.conduitWP.pairCond);
                }

            }
            else if (parentFunctC.parentMem.pub) {
                // create internal route that switches membranes;  
                // public to private;
                caller.intRnl = true;
                escapeWP.escUp = false;

            }

            if (caller.GetIOFunct().transform.InverseTransformPoint(caller.transform.position).x < -.5f)
                caller.Mirror();

            if (!caller.recursive) {
                List<List<CallFunct>> searchList = parentFunctC.extCallList;
                if (caller.intRnl)
                    searchList = parentFunctC.intCallList;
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
            Add(caller.GetIOFunct().inputWPs[0]);
            Add(caller.routingWPs[0]);
            Add(caller.routingWPs[2]);

            int cw = 0;
            for (int i = 1; i < receiver.parentObj.pubMem.condWPs.Count; ++i) {
                Waypoint condWP = receiver.parentObj.pubMem.condWPs[i];
                if (Vector3.Distance(condWP.transform.position, caller.routingWPs[0].transform.position) < Vector3.Distance(receiver.parentObj.pubMem.condWPs[cw].transform.position, caller.routingWPs[0].transform.position))
                    cw = i;
            }

            Add(receiver.parentObj.pubMem.condWPs[cw]);
        }

        AddCirc(receiver.ioFunct.routingWPs[0], receiver.parentObj);
        Add(receiver.ioFunct.returnWP);

        links[links.Count - 2].GetComponent<CircleLink>().myUpdateLG = this;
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
                l.StartCoroutine(l.UpdateLink());

        update = false;
    }

    public void UpdateRouteEnd() {
        if (!drawn)
            return;

        // connect end of sequence with closest IO entry point;
        if (routeSeq.Count > 2) {
            Vector3 test = routeSeq[routeSeq.Count - 3].transform.position;
            float d1 = Vector3.Distance(test, receiver.ioFunct.routingWPs[0].transform.position);
            float d2 = Vector3.Distance(test, receiver.ioFunct.routingWPs[1].transform.position);

            if ((d1 < d2 && !enterLeft) || (d1 >= d2 && enterLeft)) {
                // swap end waypoints to link to other IO rouWP;
                enterLeft = !enterLeft;
                if (enterLeft) {
                    links[links.Count - 2].To = receiver.ioFunct.routingWPs[0];
                    links[links.Count - 1].From = receiver.ioFunct.routingWPs[0];
                }
                else {
                    links[links.Count - 2].To = receiver.ioFunct.routingWPs[1];
                    links[links.Count - 1].From = receiver.ioFunct.routingWPs[1];
                }
                links[links.Count - 2].UpdateLink();
                links[links.Count - 1].UpdateLink();
            }
        }
    }

    public void UpdatePrivPubCond() {
        if (Vector3.Distance(escapeWP.transform.position, parentFunctC.parentMem.memCondLeft.transform.position) < Vector3.Distance(escapeWP.transform.position, parentFunctC.parentMem.memCondRight.transform.position)) {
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
                    testWP = parentFunctC.parentMem.memCondLeft;
                else if (!left && priv)
                    testWP = parentFunctC.parentMem.memCondRight;
                else if (left && !priv)
                    testWP = parentFunctC.parentObj.pubMem.memCondLeft;
                else
                    testWP = parentFunctC.parentObj.pubMem.memCondRight;
                int ind = routeSeq.IndexOf(wp);
                links[ind].From.refLinks.Remove(links[ind]);
                links[ind].From = testWP;
                testWP.refLinks.Add(links[ind]);
                links[ind - 1].To.refLinks.Remove(links[ind - 1]);
                links[ind - 1].To = testWP;
                testWP.refLinks.Add(links[ind - 1]);
                routeSeq[ind] = testWP;
                break;
            }
        }
        return testWP;
    }

}