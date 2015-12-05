using UnityEngine;
using System.Collections;
using System.Collections.Generic;

class WP {

}

public class LinkController : MonoBehaviour {
    GameObject zeroObj;

    List<Link> ls = new List<Link>();

    public Dictionary<KeyValuePair<SemanticController, SemanticController>, LinkGroup> links = new Dictionary<KeyValuePair<SemanticController, SemanticController>, LinkGroup>();

    // state variables
    bool enterLeft = false;

    // Use this for initialization
    void Awake() {
        zeroObj = new GameObject();
        zeroObj.name = "ZeroObject";
        zeroObj.transform.parent = transform;
        zeroObj.transform.position = Vector3.zero;
    }

    void Start() {
        //GameObject f = new GameObject();
        //f.name = "f";
        //f.transform.position = new Vector3(20, 0, 0);

        //GameObject t = new GameObject();
        //t.name = "t";
        //t.transform.position = new Vector3(-20, 0, 0);

        //ls.Add(Items.NewLink(f, t));
        //ls[0].transform.parent = transform;
    }

    public void LoadLinkagesFromAST(ProgramSemanticController psc) {
        foreach (var dependency in psc.MainFunction.Deps)
            AddLinks(dependency);

        foreach (ObjectSemanticController obj in psc.Objects)
            foreach (FunctionDeclSemanticController fsc in obj.Functions)
                foreach (var dependency in fsc.Deps)
                    AddLinks(dependency);

    }

    void AddLinks(KeyValuePair<ExprListSemanticController, FunctionDeclSemanticController> dependency) {
        GameObject useless = new GameObject();
        useless.name = "group";
        useless.transform.parent = transform;
        LinkGroup unorthodox = useless.AddComponent<LinkGroup>();

        CallFunct from = dependency.Key.GetComponent<CallFunct>();
        FunctCont to = dependency.Value.GetComponent<FunctCont>();

        if (from.GetIOFunct().parentFunctCont.parentObj) {
            // not SysIO;
            unorthodox.Add(from.GetIOFunct().inputWPs[0]);
            unorthodox.Add(from.routingWPs[0]);

            OBJ parentOBJ = from.GetIOFunct().parentFunctCont.parentObj;

            unorthodox.Add(from.routingWPs[1]);
            //unorthodox.Add(from.routingWPs[2]);

            if (parentOBJ != to.parentObj || from.GetIOFunct().parentFunctCont.parentMem == to.parentMem) {
                // Call links to other IO in same mem or to other external IO on other OBJ;
                Waypoint escapeWP = Items.NewWaypoint(false, "Escape" + from.GetIOFunct().parentFunctCont.name.ToString());
                escapeWP.transform.parent = from.GetIOFunct().parentFunctCont.parentMem.transform;
                from.GetIOFunct().parentFunctCont.parentMem.escWPs.Add(escapeWP);
                escapeWP.parentMem = from.GetIOFunct().parentFunctCont.parentMem;
                escapeWP.centObj = from.GetIOFunct().parentFunctCont.parentObj;
                escapeWP.myCall = from;

                Vector3 m = PositionOnMembrane(parentOBJ.pubMem.memR, from.routingWPs[1].transform.localPosition, from.GetIOFunct().parentFunctCont.transform.localEulerAngles);
                escapeWP.transform.localPosition = m;

                if (from.GetIOFunct().transform.InverseTransformPoint(from.transform.position).x < -.5f)
                    from.Mirror();

                unorthodox.Add(escapeWP);

                if (parentOBJ != to.parentObj) {
                    // External LinkContainer to other IO on other OBJ;
                    foreach (Waypoint condWP in parentOBJ.pubMem.condWPs) {
                        if (condWP.myObj == to.parentObj) {
                            from.conduitWP = condWP;
                            break;
                        }
                    }
                    unorthodox.AddCirc(from.conduitWP, parentOBJ.pubMem.transform.position);
                    unorthodox.Add(from.conduitWP.pairCond);

                    unorthodox.AddCirc(to.ioFunct.returnWP, to.parentMem.transform.position);
                }
                else
                    unorthodox.Add(to.ioFunct.routingWPs[1]);

                //unorthodox.AddCirc(to.ioFunct.returnWP, to.parentMem.transform.position);

                unorthodox.Add(to.ioFunct.returnWP);


            }
            else {
                // create internal route that switches membranes;  
                Waypoint escapeWP = Items.NewWaypoint(false, "Escape" + from.GetIOFunct().parentFunctCont.name.ToString());

                if (from.GetIOFunct().parentFunctCont.parentMem.pub == true) {
                    escapeWP.transform.parent = from.GetIOFunct().parentFunctCont.parentMem.parentObj.privMem.transform;
                    escapeWP.transform.localPosition = PositionOnMembrane(parentOBJ.privMem.memR, from.routingWPs[1].transform.localPosition, from.GetIOFunct().parentFunctCont.transform.localEulerAngles);
                }
                else {
                    escapeWP.transform.parent = from.GetIOFunct().parentFunctCont.parentMem.parentObj.pubMem.transform;
                    escapeWP.transform.localPosition = PositionOnMembrane(parentOBJ.pubMem.memR, from.routingWPs[1].transform.localPosition, from.GetIOFunct().parentFunctCont.transform.localEulerAngles);
                }

                if (from.GetIOFunct().transform.InverseTransformPoint(from.transform.position).x < -.5f) {
                    from.Mirror();
                }

                unorthodox.Add(escapeWP);

                //unorthodox.AddCirc(to.ioFunct.returnWP, to.parentMem.transform.position);
                unorthodox.Add(to.ioFunct.routingWPs[1]);
                unorthodox.Add(to.ioFunct.returnWP);
            }
        }
        else {
            // SYSIO;
            unorthodox.Add(from.GetIOFunct().inputWPs[0]);
            unorthodox.Add(from.routingWPs[0]);
            unorthodox.Add(from.routingWPs[1]);

            int cw = 0;
            for (int i = 1; i < to.parentObj.pubMem.condWPs.Count; ++i) {
                Waypoint condWP = to.parentObj.pubMem.condWPs[i];
                if (Vector3.Distance(condWP.transform.position, from.routingWPs[0].transform.position) < Vector3.Distance(to.parentObj.pubMem.condWPs[cw].transform.position, from.routingWPs[0].transform.position))
                    cw = i;
            }

            unorthodox.Add(to.parentObj.pubMem.condWPs[cw]);
<<<<<<< HEAD
            unorthodox.AddCirc(to.ioFunct.returnWP, to.parentMem.transform.position);
=======
            unorthodox.AddCirc(to.ioFunct.routingWPs[1], to.parentMem.transform.position);
            //unorthodox.Add(to.ioFunct.routingWPs[0]);


            //unorthodox.AddCirc(to.ioFunct.returnWP, to.parentMem.transform.position);
>>>>>>> 7b85efe48dab4218504f355189e7832754d1f669

        }
       // from.UpdateRouteEnd(false);

        links.Add(new KeyValuePair<SemanticController, SemanticController>(dependency.Key, dependency.Value), unorthodox);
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

    //public void UpdateRouteEnd(bool reRoute, FunctCont receiver, LinkGroup lg)
    //{
    //    // connect end of sequence with closest IO entry point;
    //    bool swap = false;
    //    Vector3 routeEndPos = routeSeq[routeSeq.Count - 1].transform.position; // first time;
    //    Waypoint removal = null;
    //    Waypoint addition = null;
    //    if (reRoute)
    //    {
    //        throw new System.Exception();
    //        //routeEndPos = routeSeq[routeSeq.Count - 2].transform.position; // IO is currently at end;
    //    }
    //    if (Vector3.Distance(routeEndPos, receiver.ioFunct.routingWPs[0].transform.position) < Vector3.Distance(routeEndPos, receiver.ioFunct.routingWPs[1].transform.position))
    //    {
    //        // right is smaller;
    //        if (enterLeft || !reRoute)
    //        {
    //            // switch to right or first time;
    //            if (reRoute)
    //            {
    //                // unplug from left;
    //                removal = receiver.ioFunct.routingWPs[1];
    //                routeSeq.Remove(removal);
    //                swap = true;
    //            }
    //            addition = receiver.ioFunct.routingWPs[0];
    //            routeSeq.Add(addition);
    //            enterLeft = false;
    //        }
    //    }
    //    else
    //    {
    //        // left is smaller;
    //        if (!enterLeft)
    //        {
    //            // switch to left;
    //            if (reRoute)
    //            {
    //                // unplug from right;
    //                removal = receiver.ioFunct.routingWPs[0];
    //                routeSeq.Remove(removal);
    //                swap = true;
    //            }
    //            addition = receiver.ioFunct.routingWPs[1];
    //            routeSeq.Add(addition);
    //            enterLeft = true;
    //        }
    //    }

    //    if (reRoute && swap)
    //    {
    //        // unplug;
    //        int swapInd;
    //        foreach (LinkContainer link in routeLinks)
    //        {
    //            if (link)
    //            {
    //                swapInd = link.waypoints.IndexOf(removal);
    //                if (swapInd >= 0)
    //                {
    //                    link.AddWaypoint(addition, swapInd);
    //                    link.RemoveWaypoint(removal);
    //                    if (routeSeq[routeSeq.Count - 2].centObj == addition.centObj)
    //                    {
    //                        // curve;
    //                        if (link.waypoints.IndexOf(routeSeq[routeSeq.Count - 2]) < link.waypoints.IndexOf(addition))
    //                        {
    //                            // sendL;
    //                            link.curvePairs.Add(new Waypoint[2] { routeSeq[routeSeq.Count - 2], addition });
    //                        }
    //                        else
    //                        {
    //                            link.curvePairs.Insert(0, new Waypoint[2] { addition, routeSeq[routeSeq.Count - 2] });
    //                        }
    //                    }
    //                }
    //            }
    //        }

    //        removal.refRoutes.Remove(routeLinks);
    //        addition.refRoutes.Add(routeLinks);
    //    }

    //}

    // Update is called once per frame
    public void FixedUpdate() {
        foreach (var pair in links)
            StartCoroutine(pair.Value.UpdateLinks());
    }

    Vector3 PositionOnMembrane(float memR, Vector3 routing1Pos, Vector3 functContLocalEulerAngles) {
        // find the parallel angle of the parent callF's side routingWP -> place WP directly above side routingWP;
        //parAng = Mathf.Atan(escWP.myCall.GetIOFunct().transform.InverseTransformPoint(routing1Pos).x / memR) * 180f / Mathf.PI;
        //if (this == escWP.myCall.GetIOFunct().parentFunctCont.parentMem)
        //{
        //    // esc and parent are on same mem -> adjust to current angle of parentFC ->
        //    alpha = (escWP.myCall.GetIOFunct().parentFunctCont.parentFC.transform.localEulerAngles.y + parAng) * Mathf.PI / 180f;
        //}
        //else
        //{
        //    // esc is on pub and parent is on priv -> factor in angle diff between membranes;
        //    float memDiff = this.transform.eulerAngles.y - escWP.myCall.GetIOFunct().parentFunctCont.parentMem.transform.eulerAngles.y;
        //    alpha = (escWP.myCall.GetIOFunct().parentFunctCont.parentFC.transform.localEulerAngles.y + parAng - memDiff) * Mathf.PI / 180f;
        // }


        float parAng = Mathf.Atan(routing1Pos.x / memR) * 180f / Mathf.PI;
        float alpha = (functContLocalEulerAngles.y - parAng) * Mathf.PI / 180f;

        return new Vector3(-memR * Mathf.Sin(alpha), 0f, memR * Mathf.Cos(alpha));
    }
}
