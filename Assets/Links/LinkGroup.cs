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

        if (caller.GetIOFunct().parentFunctCont.parentObj) {
            // not SysIO;
            // add Call internal routing WPs;
            OBJ parentOBJ = caller.GetIOFunct().parentFunctCont.parentObj;
            Add(caller.routingWPs[0]);
            if (!(parentOBJ != receiver.parentObj || caller.GetIOFunct().parentFunctCont.parentMem == receiver.parentMem) && caller.GetIOFunct().parentFunctCont.parentMem.pub)
                Add(caller.routingWPs[2]); // drops from pub to priv;
            else
                Add(caller.routingWPs[1]); //escapes out;

            // create escapeWP;
            Waypoint escapeWP = Items.NewWaypoint(false, "Escape" + caller.GetIOFunct().parentFunctCont.name.ToString());
            escapeWP.transform.parent = caller.GetIOFunct().parentFunctCont.parentMem.transform;
            caller.GetIOFunct().parentFunctCont.parentMem.escWPs.Add(escapeWP);
            escapeWP.parentMem = caller.GetIOFunct().parentFunctCont.parentMem;
            escapeWP.centObj = caller.GetIOFunct().parentFunctCont.parentObj;
            escapeWP.myCall = caller;
            escapeWP.myLG = this;
            Add(escapeWP);

            if (parentOBJ != receiver.parentObj || caller.GetIOFunct().parentFunctCont.parentMem == receiver.parentMem) {
                // Call links receiver other IO in same mem or receiver other external IO on other OBJ;   
                Vector3 m = PositionOnMembrane(parentOBJ.pubMem.memR, caller.routingWPs[1].transform.localPosition, caller.GetIOFunct().parentFunctCont.transform.localEulerAngles);
                escapeWP.transform.localPosition = m;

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
                    AddCirc(caller.conduitWP, parentOBJ.gameObject);
                    Add(caller.conduitWP.pairCond);
                }

            }
            else {
                // create internal route that switches membranes;  
                if (caller.GetIOFunct().parentFunctCont.parentMem.pub) {
                    // public to private;
                    escapeWP.transform.localPosition = PositionOnMembrane(parentOBJ.privMem.memR, caller.routingWPs[1].transform.localPosition, caller.GetIOFunct().parentFunctCont.transform.localEulerAngles);
                    escapeWP.escUp = false;
                }
                else {
                    // private to public;
                    escapeWP.transform.localPosition = PositionOnMembrane(parentOBJ.pubMem.memR, caller.routingWPs[1].transform.localPosition, caller.GetIOFunct().parentFunctCont.transform.localEulerAngles);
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

        AddCirc(receiver.ioFunct.routingWPs[0], receiver.parentObj.gameObject);
        Add(receiver.ioFunct.returnWP);
        UpdateRouteEnd();

    }

    public override IEnumerator GraphicalSolve(params int[] values) {
        foreach (var link in Links) {
            link.SmartClone();
            link.StartCoroutine(link.SetState(2, 0));
        }

        foreach (var link in Links)
            yield return link.StartCoroutine(link.SendAB(true, (int)(link.GetLength() * Settings.countDown / speedFactor), (values != null) ? values[0] : 0));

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
            yield return Links[i].StartCoroutine(Links[i].SendAB(false, (int)(Links[i].GetLength() * Settings.countDown / speedFactor), (values != null) ? values[0] : 0));

        for (int g = 0; g < afterSplit.Count - 1; ++g) {
            afterSplit[g].StartCoroutine(afterSplit[g].GraphicalReturn(1));
        }
        if (afterSplit.Count > 0)
            yield return afterSplit[afterSplit.Count - 1].StartCoroutine(afterSplit[afterSplit.Count - 1].GraphicalReturn(1));
    }

    public void Add(Waypoint wp) {
        routeSeq.Add(wp);
        if (routeSeq.Count > 1)
            links.Add(Items.NewStraightLink(routeSeq[routeSeq.Count - 2].gameObject, routeSeq[routeSeq.Count - 1].gameObject, transform));
    }

    public void AddAt(Waypoint wp, int ind) {
        routeSeq.Insert(ind, wp);
        if (routeSeq.Count > 1)
            links.Insert(ind, Items.NewStraightLink(routeSeq[routeSeq.Count - 2].gameObject, routeSeq[routeSeq.Count - 1].gameObject, transform));

    }


    public void AddSubPath(string n, params Waypoint[] wps) {
        if (wps.Length < 2)
            throw new NotImplementedException();

        GameObject go = new GameObject();
        go.name = n;
        go.transform.parent = transform;
        go.transform.parent.name = n;

        LinkGroup lg = go.AddComponent<LinkGroup>();
        foreach (Waypoint wp in wps) {
            lg.Add(wp);
        }

        afterSplit.Add(lg);
    }

    public void Remove(Waypoint wp) {
        int ind = routeSeq.IndexOf(wp);
        routeSeq.Remove(wp);
        Destroy(links[ind - 1].gameObject);
        links.RemoveAt(ind - 1);

    }

    public void RemoveAt(int ind) {
        Destroy(links[ind - 1].gameObject);
        links.RemoveAt(ind - 1);
        routeSeq.RemoveAt(ind);
    }

    public void AddCirc(Waypoint wp, GameObject center) {
        routeSeq.Add(wp);
        if (routeSeq.Count == 1)
            throw new System.Exception();

        links.Add(Items.NewCircleLink(routeSeq[routeSeq.Count - 2].gameObject, routeSeq[routeSeq.Count - 1].gameObject, center, transform));
    }

    public void AddCircAt(Waypoint wp, GameObject center, int ind) {
        routeSeq.Insert(ind, wp);
        if (routeSeq.Count == 1)
            throw new System.Exception();

        links.Insert(ind, Items.NewCircleLink(routeSeq[routeSeq.Count - 2].gameObject, routeSeq[routeSeq.Count - 1].gameObject, center, transform));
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
        foreach (Link l in Links)
            l.StartCoroutine(l.UpdateLinks());
        foreach (LinkGroup g in afterSplit)
            g.StartCoroutine(g.UpdateLinks());
        yield return null;
    }

    public void UpdateRouteEnd() {
        if (!drawn)
            return;

        // connect end of sequence with closest IO entry point;\
        if (routeSeq.Count > 2) {
            Vector3 test = routeSeq[routeSeq.Count - 3].transform.position;
            float d1 = Vector3.Distance(test, receiver.ioFunct.routingWPs[0].transform.position);
            float d2 = Vector3.Distance(test, receiver.ioFunct.routingWPs[1].transform.position);

            if ((d1 < d2 && !enterLeft) || (d1 >= d2 && enterLeft)) {
                // swap end waypoints to link to other IO rouWP;
                enterLeft = !enterLeft;
                if (enterLeft) {
                    links[links.Count - 2].To = receiver.ioFunct.routingWPs[0].gameObject;
                    links[links.Count - 1].From = receiver.ioFunct.routingWPs[0].gameObject;
                }
                else {
                    links[links.Count - 2].To = receiver.ioFunct.routingWPs[1].gameObject;
                    links[links.Count - 1].From = receiver.ioFunct.routingWPs[1].gameObject;
                }
                links[links.Count - 2].UpdateLinks();
                links[links.Count - 1].UpdateLinks();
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