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
        FunctCont parentFunctC = caller.GetIOFunct().parentFunctCont;
        if (parentFunctC == receiver) {
            caller.selfInd = 0;
            caller.recursive = true;
            caller.routingWPs[0].recursive = true;
            caller.routingWPs[1].recursive = true;
        }

        if (parentFunctC.name != "SYSIO") {            
            parentFunctC.parentObj.extLinkGs.Add(this);
            if (!caller.recursive) {
                bool newAdd = true;
                foreach (List<CallFunct> brackCall in parentFunctC.callList)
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
                    parentFunctC.callList.Add(brackCall);
                }
            }
            // not SysIO;
            // add Call internal routing WPs;
            OBJ parentOBJ = parentFunctC.parentObj;
            Add(caller.routingWPs[0]);
            if (!(parentOBJ != receiver.parentObj || parentFunctC.parentMem == receiver.parentMem) && parentFunctC.parentMem.pub)
                Add(caller.routingWPs[2]); // drops from pub to priv;
            else
                Add(caller.routingWPs[1]); //escapes out;

            // create escapeWP;
            Waypoint escapeWP = Items.NewWaypoint(false, "Escape" + parentFunctC.name.ToString());
            escapeWP.transform.parent = parentFunctC.parentMem.transform;
            parentFunctC.parentMem.escWPs.Add(escapeWP);
            escapeWP.parentMem = parentFunctC.parentMem;
            escapeWP.centObj = parentFunctC.parentObj;
            escapeWP.myCall = caller;
            Add(escapeWP);

            if (parentOBJ != receiver.parentObj || parentFunctC.parentMem == receiver.parentMem) {
                // Call links receiver other IO in same mem or receiver other external IO on other OBJ;   
                Vector3 m = PositionOnMembrane(parentOBJ.pubMem.memR, caller.routingWPs[1].transform.localPosition, parentFunctC.transform.localEulerAngles);
                escapeWP.transform.localPosition = m;
                if (parentFunctC == receiver) {
                    escapeWP.recursive = true;
                }

                if (caller.GetIOFunct().transform.InverseTransformPoint(caller.transform.position).x < -.5f)
                    caller.Mirror();

                if (parentOBJ != receiver.parentObj) {
                    // External -> find corresponding conduit WP;
                    foreach (Waypoint condWP in parentOBJ.pubMem.condWPs) {
                        if (condWP.myObj == receiver.parentObj) {
                            caller.conduitWP = condWP;
                            break;
                        }
                    }

                    // Add curves;
                    AddCirc(caller.conduitWP, parentOBJ);
                    Add(caller.conduitWP.pairCond);
                }

            }
            else {
                // create internal route that switches membranes;  
                if (parentFunctC.parentMem.pub) {
                    // public to private;
                    escapeWP.transform.localPosition = PositionOnMembrane(parentOBJ.privMem.memR, caller.routingWPs[1].transform.localPosition, parentFunctC.transform.localEulerAngles);
                    escapeWP.escUp = false;
                }
                else {
                    // private to public;
                    escapeWP.transform.localPosition = PositionOnMembrane(parentOBJ.pubMem.memR, caller.routingWPs[1].transform.localPosition, parentFunctC.transform.localEulerAngles);
                }

                if (caller.GetIOFunct().transform.InverseTransformPoint(caller.transform.position).x < -.5f)
                    caller.Mirror();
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

    public override IEnumerator GraphicalSolve(params int[] values) {
        foreach (var link in Links) {
            link.SmartClone();
            link.StartCoroutine(link.SetState(2, 0));
        }

        foreach (var link in Links)
            yield return link.StartCoroutine(link.SendAB(true, (int)(link.GetLength() * Settings.countDown / speedFactor), (values != null && values.Length > 0) ? values[0] : 0));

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
            yield return Links[i].StartCoroutine(Links[i].SendAB(false, (int)(Links[i].GetLength() * Settings.countDown / speedFactor), (values != null && values.Length > 0) ? values[0] : 0));

        for (int g = 0; g < afterSplit.Count - 1; ++g) {
            afterSplit[g].StartCoroutine(afterSplit[g].GraphicalReturn(1));
        }
        if (afterSplit.Count > 0)
            yield return afterSplit[afterSplit.Count - 1].StartCoroutine(afterSplit[afterSplit.Count - 1].GraphicalReturn(1));

    }

    public void Add(Waypoint wp) {
        routeSeq.Add(wp);
        if (routeSeq.Count > 1)
            links.Add(Items.NewStraightLink(routeSeq[routeSeq.Count - 2], routeSeq[routeSeq.Count - 1], transform));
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

    // UPDATE Functions;
    public IEnumerator UpdateLinks() {
        if (update)
            yield break;

        update = true;
        yield return null;
        foreach (Link l in Links)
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

    // REFERENCE Functions;
    Vector3 PositionOnMembrane(float memR, Vector3 routing1Pos, Vector3 functContLocalEulerAngles) {
        // find the parallel angle of the parent callF's side routingWP -> place WP directly above side routingWP;
        //parAng = Mathf.Atan(escWP.myCall.GetIOFunct().transform.InverseTransformPoint(routing1Pos).x / memR) * 180f / Mathf.PI;
        //if (this == escWP.myCall.GetIOFunct().parentFunctCont.parentMem)
        //{
        //    // esc and parent are on same mem -> adjust receiver current angle of parentFC ->
        //    alpha = (escWP.myCall.GetIOFunct().parentFunctCont.parentFC.transform.localEulerAngles.y + parAng) * Mathf.PI / 180f;
        //}
        //else
        //{
        //    // esc is on pub and parent is on priv -> facreceiverr in angle diff between membranes;
        //    float memDiff = this.transform.eulerAngles.y - escWP.myCall.GetIOFunct().parentFunctCont.parentMem.transform.eulerAngles.y;
        //    alpha = (escWP.myCall.GetIOFunct().parentFunctCont.parentFC.transform.localEulerAngles.y + parAng - memDiff) * Mathf.PI / 180f;
        // }


        float parAng = Mathf.Atan(routing1Pos.x / memR) * 180f / Mathf.PI;
        float alpha = (functContLocalEulerAngles.y - parAng) * Mathf.PI / 180f;

        return new Vector3(-memR * Mathf.Sin(alpha), 0f, memR * Mathf.Cos(alpha));
    }
}