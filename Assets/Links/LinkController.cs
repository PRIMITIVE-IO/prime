using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class LinkController : MonoBehaviour {

    // Persistent Objects;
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
        emptyLG = Items.NewLinkGroup("useless");
        emptyLG.transform.SetParent(transform, false);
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

    }

    void LinkIntraFunction(ExprSemanticController parent) {
        if (parent is ExprLetSemanticController) {
            var cast = parent as ExprLetSemanticController;

            //link parent's child and bindings
            LinkIntraFunction(cast.Expr);
            foreach (var binding in cast.Bindings)
                LinkIntraFunction(binding.Value);

            //link parent to its child
            // write this...? -> was warning ("not doing this");

        }
        else if (parent is ExprListSemanticController) {
            var cast = parent as ExprListSemanticController;

            for (int i = 1; i < cast.Children.Count; ++i) {
                //link parent to its children
                if (!(cast.Children[i] is ExprLetSemanticController)) {
                    LinkGroup lg = Items.NewLinkGroup("linkGroupExpSem");
                    lg.transform.SetParent(cast.transform, false);

                    // RELINK
                    //   lg.Add(cast.GetComponent<Function>().inputWPs[i - 1]);
                    //     if (cast.Children[i].GetComponent<Function>())
                    //       lg.Add(cast.Children[i].GetComponent<Function>().returnWP);

                    links.Add(new KeyValuePair<SemanticController, SemanticController>(cast, cast.Children[i]), lg);
                }
                //link parent's children
                LinkIntraFunction(cast.Children[i]);
            }
        }
        else if (parent is ExprVarSemanticController) {
            ExprVarSemanticController exVrSem = (ExprVarSemanticController)parent;
            if (exVrSem.GetComponent<CallFunct>() && exVrSem.Source.GetComponent<FunctCont>()) {
                CallFunct callF = exVrSem.GetComponent<CallFunct>();
                callF.name = "CALL:" + exVrSem.Source.name.ToString();
                callF.label.text = callF.name;

                linkG = Items.NewLinkGroup("LinkGroup");
                linkG.transform.SetParent(callF.transform, false);
                linkG.name = "linkGroupCIO";

                linkG.LinkCallToIO(callF, exVrSem.Source.GetComponent<FunctCont>().ioFunct);
                linkG.drawn = true;
                links.Add(new KeyValuePair<SemanticController, SemanticController>(exVrSem, exVrSem.Source), linkG);
            }
        }
    }

    void LinkCallToIOorVar(KeyValuePair<SemanticController, SemanticController> dependency) {
        linkG = Items.NewLinkGroup("LinkGroup");
        linkG.transform.SetParent(dependency.Key.transform, false);
        if (dependency.Value is FunctionDeclSemanticController) {
            linkG.name = "linkGroupCIO";

            linkG.LinkCallToIO(dependency.Key.GetComponent<CallFunct>(), dependency.Value.GetComponent<FunctCont>().ioFunct);
            linkG.drawn = true;
            links.Add(new KeyValuePair<SemanticController, SemanticController>(dependency.Key, dependency.Value), linkG);
        }
        else {
            linkG.name = "linkGroupVarDecl";

            linkG.LinkCallToVal(dependency.Value.GetComponent<CallFunct>(), dependency.Key.GetComponent<HoldFunct>());
            linkG.drawn = true;
            links.Add(new KeyValuePair<SemanticController, SemanticController>(dependency.Key, dependency.Value), linkG);
        }
    }

    public IEnumerator Highlight(FunctCont fc, int state) {
        fc.SetState(state, Settings.countDown);
        /*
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

        */
        foreach (CallFunct callF in fc.callList) {
            if (state == 3) {
                if (callF.mySendLinks.Count > 0)
                    callF.mySendLinks[0].StartCoroutine(callF.mySendLinks[0].SetState(1, Settings.countDown));
                if (callF.receiverIO)
                    callF.receiverIO.parentFunctCont.SetState(1, Settings.countDown);
            }
            else {
                if (callF.mySendLinks.Count > 0)
                    callF.mySendLinks[0].StartCoroutine(callF.mySendLinks[0].SetState(state, Settings.countDown));
                if (callF.receiverIO)
                    callF.receiverIO.parentFunctCont.SetState(state, Settings.countDown);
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