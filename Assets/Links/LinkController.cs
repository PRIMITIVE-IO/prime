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
    bool enterLeft = true;

    // INIT Functions;
    void Awake() {
        zeroObj = new GameObject();
        zeroObj.name = "ZeroObject";
        zeroObj.transform.parent = transform;
        zeroObj.transform.position = Vector3.zero;
    }

    public void LoadLinkagesFromAST(ProgramSemanticController psc) {
        //connect function calls to functions
        foreach (var dependency in psc.MainFunction.Deps)
            LinkCallToIO(dependency);

        foreach (ObjectSemanticController obj in psc.Objects)
            foreach (FunctionDeclSemanticController fsc in obj.Functions)
                foreach (var dependency in fsc.Deps)
                    LinkCallToIO(dependency);

        //connect the insides of a function
        foreach (ObjectSemanticController obj in psc.Objects)
            foreach (FunctionDeclSemanticController fsc in obj.Functions)
                LinkInsides(fsc, fsc.Expr);
    }

    // ACTION Functions;
    void LinkInsides(SemanticController from, SemanticController to) {
        //note: LinkInsides doesn't really work, yet.
        if (to is ExprLetSemanticController) {
            LinkInsides(from, ((ExprLetSemanticController)to).Expr);
        } else if (to is ExprListSemanticController && !(to is EmptyList)) {
            GameObject groupGO = new GameObject();
            groupGO.name = "group";
            groupGO.transform.parent = transform;
            linkG = groupGO.AddComponent<LinkGroup>();

            if (from is FunctionDeclSemanticController) {
                FunctCont fromFunct = from.GetComponent<FunctCont>();
                linkG.Add(fromFunct.ioFunct.returnWP);
            } else {
                Function fromFunct = from.GetComponent<Function>();
                linkG.Add(fromFunct.returnWP);
            }

            Function toFunct = to.GetComponent<Function>();

            switch (to.name) {
                case "COMP":
                    int wayIndx = 0;// toFunct.inputWPs.IndexOf(waypoints[1]);
                    if (wayIndx == 0 || wayIndx == 2) {
                        linkG.Add(toFunct.routingWPs[0]); //LHS link needs to go through LHS path and then to 0;
                    } else if (wayIndx == 1 || wayIndx == 3) {
                        linkG.Add(toFunct.routingWPs[1]); //RHS link needs to go through RHS path and then to 0;
                    }
                    linkG.Add(toFunct.returnWP);
                    break;
                case "CALL":
                    linkG.Add(toFunct.returnWP);
                    break;
                default:
                    linkG.Add(toFunct.inputWPs[0]);
                    break;
            }


            links.Add(new KeyValuePair<SemanticController, SemanticController>(from, to), linkG);

            ExprListSemanticController toCast = (ExprListSemanticController)to;
            foreach (var child in toCast.Children) {
                LinkInsides(to, child);
            }
        }
    }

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

            // create escapeWP;
            Waypoint escapeWP = Items.NewWaypoint(false, "Escape" + caller.GetIOFunct().parentFunctCont.name.ToString());
            escapeWP.transform.parent = caller.GetIOFunct().parentFunctCont.parentMem.transform;
            caller.GetIOFunct().parentFunctCont.parentMem.escWPs.Add(escapeWP);
            escapeWP.parentMem = caller.GetIOFunct().parentFunctCont.parentMem;
            escapeWP.centObj = caller.GetIOFunct().parentFunctCont.parentObj;
            escapeWP.myCall = caller;
            escapeWP.myLC = this;
            linkG.Add(escapeWP);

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
                    linkG.AddCirc(caller.conduitWP, parentOBJ.gameObject);
                    linkG.Add(caller.conduitWP.pairCond);
                }

            } else {
                // create internal route that switches membranes;  
                if (caller.GetIOFunct().parentFunctCont.parentMem.pub) {
                    // public to private;
                    escapeWP.transform.localPosition = PositionOnMembrane(parentOBJ.privMem.memR, caller.routingWPs[1].transform.localPosition, caller.GetIOFunct().parentFunctCont.transform.localEulerAngles);
                    escapeWP.escUp = false;
                } else {
                    // private to public;
                    escapeWP.transform.localPosition = PositionOnMembrane(parentOBJ.pubMem.memR, caller.routingWPs[1].transform.localPosition, caller.GetIOFunct().parentFunctCont.transform.localEulerAngles);
                }

                if (caller.GetIOFunct().transform.InverseTransformPoint(caller.transform.position).x < -.5f)
                    caller.Mirror();
            }
        } else {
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

        linkG.AddCirc(receiver.ioFunct.routingWPs[0], receiver.parentObj.gameObject);
        linkG.Add(receiver.ioFunct.returnWP);
        UpdateRouteEnd();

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

    public void UpdateRouteEnd() {
        // connect end of sequence with closest IO entry point;
        Vector3 test = linkG.routeSeq[linkG.routeSeq.Count - 3].transform.position;
        float d1 = Vector3.Distance(test, receiver.ioFunct.routingWPs[0].transform.position);
        float d2 = Vector3.Distance(test, receiver.ioFunct.routingWPs[1].transform.position);

        if ((d1 < d2 && !enterLeft) || (d1 >= d2 && enterLeft)) {
            linkG.RemoveAt(linkG.routeSeq.Count - 1);
            linkG.RemoveAt(linkG.routeSeq.Count - 1);

            enterLeft = !enterLeft;
            if (enterLeft) {
                linkG.AddCirc(receiver.ioFunct.routingWPs[0], receiver.parentObj.gameObject);
                linkG.Add(receiver.ioFunct.returnWP);
            } else {
                linkG.AddCirc(receiver.ioFunct.routingWPs[1], receiver.parentObj.gameObject);
                linkG.Add(receiver.ioFunct.returnWP);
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