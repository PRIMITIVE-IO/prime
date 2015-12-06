using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class LinkController : MonoBehaviour {

    // Persistent Objects;
    GameObject zeroObj;
    List<Link> ls = new List<Link>();
    public Dictionary<KeyValuePair<SemanticController, SemanticController>, LinkGroup> links = new Dictionary<KeyValuePair<SemanticController, SemanticController>, LinkGroup>();
    LinkGroup linkG;
    CallFunct caller;
    FunctCont receiver;

    // state variables
    bool enterLeft = false;

    // INIT Functions;
    void Awake() {
        zeroObj = new GameObject();
        zeroObj.name = "ZeroObject";
        zeroObj.transform.parent = transform;
        zeroObj.transform.position = Vector3.zero;
    }

    public void LoadLinkagesFromAST(ProgramSemanticController psc) {
        foreach (var dependency in psc.MainFunction.Deps)
            LinkCallToIO(dependency);

        foreach (ObjectSemanticController obj in psc.Objects)
            foreach (FunctionDeclSemanticController fsc in obj.Functions)
                foreach (var dependency in fsc.Deps)
                    LinkCallToIO(dependency);

    }

    // ACTION Functions;
    void LinkCallToIO(KeyValuePair<ExprListSemanticController, FunctionDeclSemanticController> dependency) {
        GameObject groupGO = new GameObject();
        groupGO.name = "group";
        groupGO.transform.parent = transform;
        linkG = groupGO.AddComponent<LinkGroup>();

        caller = dependency.Key.GetComponent<CallFunct>();
        receiver = dependency.Value.GetComponent<FunctCont>();

        if (caller.GetIOFunct().parentFunctCont.parentObj) {
            // not SysIO;
            // add Call internal routing WPs;
            OBJ parentOBJ = caller.GetIOFunct().parentFunctCont.parentObj;
            linkG.Add(caller.routingWPs[0]);
            if (!(parentOBJ != receiver.parentObj || caller.GetIOFunct().parentFunctCont.parentMem == receiver.parentMem) && caller.GetIOFunct().parentFunctCont.parentMem.pub)
                linkG.Add(caller.routingWPs[2]); // drops from pub to priv;
            else
                linkG.Add(caller.routingWPs[1]); //escapes out;

            if (parentOBJ != receiver.parentObj || caller.GetIOFunct().parentFunctCont.parentMem == receiver.parentMem) {
                // Call links receiver other IO in same mem or receiver other external IO on other OBJ;
                Waypoint escapeWP = Items.NewWaypoint(false, "Escape" + caller.GetIOFunct().parentFunctCont.name.ToString());
                escapeWP.transform.parent = caller.GetIOFunct().parentFunctCont.parentMem.transform;
                caller.GetIOFunct().parentFunctCont.parentMem.escWPs.Add(escapeWP);
                escapeWP.parentMem = caller.GetIOFunct().parentFunctCont.parentMem;
                escapeWP.centObj = caller.GetIOFunct().parentFunctCont.parentObj;
                escapeWP.myCall = caller;
                escapeWP.myLC = this;

                Vector3 m = PositionOnMembrane(parentOBJ.pubMem.memR, caller.routingWPs[1].transform.localPosition, caller.GetIOFunct().parentFunctCont.transform.localEulerAngles);
                escapeWP.transform.localPosition = m;

                if (caller.GetIOFunct().transform.InverseTransformPoint(caller.transform.position).x < -.5f)
                    caller.Mirror();

                linkG.Add(escapeWP);

                if (parentOBJ != receiver.parentObj) {
                    // External -> find corresponding conduit WP;
                    foreach (Waypoint condWP in parentOBJ.pubMem.condWPs) {
                        if (condWP.myObj == receiver.parentObj) {
                            caller.conduitWP = condWP;
                            break;
                        }
                    }

                    // Add curves;
                    linkG.AddCirc(caller.conduitWP, parentOBJ.gameObject);
                    linkG.Add(caller.conduitWP.pairCond);

                }

            }
            else {
                // create internal route that switches membranes;  
                Waypoint escapeWP = Items.NewWaypoint(false, "Escape" + caller.GetIOFunct().parentFunctCont.name.ToString());

                if (caller.GetIOFunct().parentFunctCont.parentMem.pub) {
                    // public to private;
                    escapeWP.transform.parent = caller.GetIOFunct().parentFunctCont.parentMem.parentObj.privMem.transform;
                    escapeWP.transform.localPosition = PositionOnMembrane(parentOBJ.privMem.memR, caller.routingWPs[1].transform.localPosition, caller.GetIOFunct().parentFunctCont.transform.localEulerAngles);
                    escapeWP.escUp = false;
                }
                else {
                    // private to public;
                    escapeWP.transform.parent = caller.GetIOFunct().parentFunctCont.parentMem.parentObj.pubMem.transform;
                    escapeWP.transform.localPosition = PositionOnMembrane(parentOBJ.pubMem.memR, caller.routingWPs[1].transform.localPosition, caller.GetIOFunct().parentFunctCont.transform.localEulerAngles);
                }

                if (caller.GetIOFunct().transform.InverseTransformPoint(caller.transform.position).x < -.5f)
                    caller.Mirror();

                linkG.Add(escapeWP);

            }
        }
        else {
            // SYSIO;
            linkG.Add(caller.GetIOFunct().inputWPs[0]);
            linkG.Add(caller.routingWPs[0]);
            linkG.Add(caller.routingWPs[2]);

            int cw = 0;
            for (int i = 1; i < receiver.parentObj.pubMem.condWPs.Count; ++i) {
                Waypoint condWP = receiver.parentObj.pubMem.condWPs[i];
                if (Vector3.Distance(condWP.transform.position, caller.routingWPs[0].transform.position) < Vector3.Distance(receiver.parentObj.pubMem.condWPs[cw].transform.position, caller.routingWPs[0].transform.position))
                    cw = i;
            }

            linkG.Add(receiver.parentObj.pubMem.condWPs[cw]);

        }
        UpdateRouteEnd(false);

        links.Add(new KeyValuePair<SemanticController, SemanticController>(dependency.Key, dependency.Value), linkG);
    }

    public IEnumerator Highlight(FunctCont fc, int state) {
        fc.SetState(state, Settings.countDown);
        var fdc = fc.GetComponent<FunctionDeclSemanticController>();
        foreach (var dep in fdc.Deps) {
            var a = links[new KeyValuePair<SemanticController, SemanticController>(dep.Key, dep.Value)];
            a.StartCoroutine(a.SetState(state, Settings.countDown));

            dep.Value.GetComponent<FunctCont>().SetState(state, Settings.countDown);
        }
        yield return null;
    }

    // UPDATE;
    public void Update() {
        foreach (var pair in links)
            StartCoroutine(pair.Value.UpdateLinks());
    }

    public void UpdateRouteEnd(bool reRoute) {
        // connect end of sequence with closest IO entry point;
        bool swap = false;
        Vector3 routeEndPos = linkG.routeSeq[linkG.routeSeq.Count - 1].transform.position; // first time;
        Waypoint removal = null;
        Waypoint addition = null;
        if (reRoute)
            routeEndPos = linkG.routeSeq[linkG.routeSeq.Count - 2].transform.position; // IO is currently at end;

        if (Vector3.Distance(routeEndPos, receiver.ioFunct.routingWPs[0].transform.position) < Vector3.Distance(routeEndPos, receiver.ioFunct.routingWPs[1].transform.position)) {
            // right is smaller;
            if (enterLeft || !reRoute) {
                // switch receiver right or first time;
                if (reRoute) {
                    // unplug caller left;
                    removal = receiver.ioFunct.routingWPs[1];
                    linkG.Remove(removal);
                    swap = true;
                }
                addition = receiver.ioFunct.routingWPs[0];
                linkG.AddCirc(addition, receiver.parentObj.gameObject);
                enterLeft = false;
            }
        }
        else {
            // left is smaller;
            if (!enterLeft) {
                // switch receiver left;
                if (reRoute) {
                    // unplug caller right;
                    removal = receiver.ioFunct.routingWPs[0];
                    linkG.Remove(removal);
                    swap = true;
                }
                addition = receiver.ioFunct.routingWPs[1];
                linkG.AddCirc(addition, receiver.parentObj.gameObject);
                enterLeft = true;
            }
        }

        if (reRoute && swap) {
            // unplug;
            Debug.Log("yes");            
            int swapInd;
            foreach (Link link in linkG.links) {
                if (link) {                    
                    swapInd = linkG.routeSeq.IndexOf(removal);
                    if (swapInd >= 0) {
                        linkG.AddAt(addition, swapInd);
                        if (linkG.routeSeq[linkG.routeSeq.Count - 2].centObj == addition.centObj) {
                            // curve;                            
                            if (linkG.routeSeq.IndexOf(linkG.routeSeq[linkG.routeSeq.Count - 2]) < linkG.routeSeq.IndexOf(addition))
                                linkG.AddCirc(addition, receiver.parentObj.gameObject); // sendL;
                            else
                                linkG.AddCircAt(addition, receiver.parentObj.gameObject, 0);
                        }
                    }
                }
            }

            // removal.refRoutes.Remove(linkG.links);
            //    addition.refRoutes.Add(linkG.links);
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
