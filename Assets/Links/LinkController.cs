using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class LinkController : MonoBehaviour {

    // Persistent Objects;
    GameObject zeroObj;
    List<Link> ls = new List<Link>();
    private Dictionary<KeyValuePair<SemanticController, SemanticController>, LinkGroup> links = new Dictionary<KeyValuePair<SemanticController, SemanticController>, LinkGroup>();
    public LinkGroup Links(SemanticController from, SemanticController to) {
        LinkGroup value;
        if (links.TryGetValue(new KeyValuePair<SemanticController, SemanticController>(from, to), out value))
            return value;
        else
            return emptyLG;
    }

    LinkGroup linkG;   
    LinkGroup emptyLG; // Do not set outside of Awake..

    // INIT Functions;
    void Awake() {
        zeroObj = new GameObject();
        zeroObj.name = "ZeroObject";
        zeroObj.transform.parent = transform;
        zeroObj.transform.position = Vector3.zero;

        GameObject usele = new GameObject();
        usele.name = "useless";
        usele.transform.parent = transform;
        emptyLG = usele.AddComponent<LinkGroup>();
    }

    public void LoadLinkagesFromAST(ProgramSemanticController psc) {
        //connect function calls to functions
        foreach (var dependency in psc.MainFunction.Deps)
            LinkCallToIOorVar(dependency);

        foreach (ObjectSemanticController obj in psc.Objects)
            foreach (FunctionDeclSemanticController fsc in obj.Functions)
                foreach (var dependency in fsc.Deps)
                    LinkCallToIOorVar(dependency);

        //connect the insides of a function
        foreach (ObjectSemanticController obj in psc.Objects)
            foreach (FunctionDeclSemanticController fsc in obj.Functions)
                LinkIntraFunction(fsc.Expr);

        foreach (var l in links) {
            if (l.Value.gameObject.name != "linkGroupCIO") {
                l.Value.shown = false;
            }
        }
    }

    void LinkIntraFunction(ExprSemanticController parent) {
        if (parent is ExprLetSemanticController) {
            var cast = parent as ExprLetSemanticController;

            //link parent's child and bindings
            LinkIntraFunction(cast.Expr);
            foreach (var binding in cast.Bindings)
                LinkIntraFunction(binding.Value);

            //link parent to its child
#warning not doing this.

        }
        else if (parent is ExprListSemanticController) {
            var cast = parent as ExprListSemanticController;

            for (int i = 1; i < cast.Children.Count; ++i) {
                //link parent to its children
                if (!(cast.Children[i] is ExprLetSemanticController)) {
                    GameObject go = new GameObject();
                    go.name = "linkGroupExpSem";
                    go.transform.SetParent(cast.transform, false);
                    LinkGroup lg = go.AddComponent<LinkGroup>();

                    lg.Add(cast.GetComponent<Function>().inputWPs[i - 1]);
                    if (cast.Children[i].GetComponent<Function>())
                        lg.Add(cast.Children[i].GetComponent<Function>().returnWP);

                    links.Add(new KeyValuePair<SemanticController, SemanticController>(cast, cast.Children[i]), lg);
                }
                //link parent's children
                LinkIntraFunction(cast.Children[i]);
            }
        }
        else if (parent is ExprVarSemanticController) {
            return;
            var cast = parent as ExprVarSemanticController;

            //try to link it to its source. 
            if (cast.Source) {
                GameObject go = new GameObject();
                go.name = "linkGroupExpVar";
                LinkGroup lg = go.AddComponent<LinkGroup>();
                if (cast.Source.GetComponent<FunctCont>()) {
                    go.transform.SetParent(cast.Source.GetComponent<FunctCont>().ioFunct.transform, false);
                    cast.Source.GetComponent<FunctCont>().ioFunct.mySendLinks.Add(lg);
                }
                else
                    go.transform.SetParent(cast.Source.transform, false);
                

                if (cast.Source is FunctionDeclSemanticController) {
                    FunctCont graph = cast.Source.GetComponent<FunctCont>();
                    if (cast.ID != (cast.Source as FunctionDeclSemanticController).ID)
                        lg.Add(graph.ioFunct.InputWPByName(cast.ID));
                    else
                        lg.Add(graph.ioFunct.returnWP);
                }
                else {
                    // var?                   
                    Function graph = cast.Source.GetComponent<Function>();
                    lg.Add(graph.returnWP);
                    if (graph.GetComponent<HoldFunct>()) {
                        // go to nucleus;
                        Idk idk1 = cast.GetComponent<Idk>();
                        Membrane parentMem = idk1.transform.parent.GetComponent<Waypoint>().transform.parent.GetComponent<Function>().GetIOFunct().parentFunctCont.parentMem;
                        Waypoint newEsc = Items.NewWaypoint(false, "escVar");
                        newEsc.escUp = false;
                        newEsc.toNuc = true;
                        newEsc.transform.parent = parentMem.transform;
                        parentMem.escWPs.Add(newEsc);
                        newEsc.myEscPair = idk1.returnWP;
                        lg.AddCirc(newEsc, parentMem.parentObj);
                        lg.links[lg.links.Count - 1].GetComponent<CircleLink>().tailOut = true;
                    }
                }

                Idk idk = cast.GetComponent<Idk>();
                lg.Add(idk.returnWP);

                if (cast.Source is FunctionDeclSemanticController) {
                    if (idk.transform.parent.parent.GetComponent<Monad>())
                        idk.transform.parent.parent.GetComponent<Monad>().Thread(lg);
                }

                links.Add(new KeyValuePair<SemanticController, SemanticController>(cast.Source, cast), lg);
            }
        }
    }

    void LinkCallToIOorVar(KeyValuePair<SemanticController, SemanticController> dependency) {
        GameObject groupGO = new GameObject();
        groupGO.transform.parent = dependency.Key.transform;
        linkG = groupGO.AddComponent<LinkGroup>();

        if (dependency.Value is FunctionDeclSemanticController) {
            groupGO.name = "linkGroupCIO";

            linkG.LinkCallToIO(dependency.Key.GetComponent<CallFunct>(), dependency.Value.GetComponent<FunctCont>());
            linkG.drawn = true;
            links.Add(new KeyValuePair<SemanticController, SemanticController>(dependency.Key, dependency.Value), linkG);
        }
        else {
            groupGO.name = "linkGroupVarDecl";

            linkG.LinkCallToVal(dependency.Value.GetComponent<CallFunct>(), dependency.Key.GetComponent<HoldFunct>());
            linkG.drawn = true;
            links.Add(new KeyValuePair<SemanticController, SemanticController>(dependency.Key, dependency.Value), linkG);
        }
    }

    public IEnumerator Highlight(FunctCont fc, int state) {
        fc.SetState(state, Settings.countDown);
        var fdc = fc.GetComponent<FunctionDeclSemanticController>();
        foreach (var dep in fdc.Deps) {

            var a = links[new KeyValuePair<SemanticController, SemanticController>(dep.Key, dep.Value)];
            int linkState = state;
            if (state == 3)
                linkState = 1;

            a.StartCoroutine(a.SetState(linkState, Settings.countDown));

            if (dep.Value.GetComponent<FunctCont>()) {
                if (state == 3 && !dep.Value.GetComponent<FunctCont>().inactive)
                    dep.Value.GetComponent<FunctCont>().SetState(1, Settings.countDown);
                else
                    dep.Value.GetComponent<FunctCont>().SetState(state, Settings.countDown);
            }
        }
        yield return null;
    }

    //void RecursiveToggleFunctContLinks(SemanticController prev, ExprSemanticController e, bool t) {
    //    if (e is ExprListSemanticController) {
    //        ExprListSemanticController cast = (ExprListSemanticController)e;
    //        for (int i = 1; i < cast.Children.Count; ++i) {
    //            RecursiveToggleFunctContLinks(cast, cast.Children[i], t);
    //        }
    //    } else if (e is ExprLetSemanticController) {
    //        ExprLetSemanticController cast = (ExprLetSemanticController)e;
    //        foreach (var binding in cast.Bindings) { 
    //            RecursiveToggleFunctContLinks(binding.Value, cast.Expr, t);
    //        }
    //    }

    //    Links(prev, e).enabled = t;
    //}

    //public void ToggleFunctContLinks(FunctionDeclSemanticController f, bool on) {
    //    RecursiveToggleFunctContLinks(f, f.Expr, on);
    //}

    // UPDATE;

    public void UpdateAllLinks() {
        foreach (var pair in links)
            pair.Value.StartCoroutine(pair.Value.UpdateLinks());
    }

}