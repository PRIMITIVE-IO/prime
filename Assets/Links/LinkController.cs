using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class LinkController : MonoBehaviour {

    // Persistent Objects;
    public Dictionary<KeyValuePair<SemanticController, SemanticController>, LinkGroup> links = new Dictionary<KeyValuePair<SemanticController, SemanticController>, LinkGroup>();
    public LinkGroup Links(SemanticController from, SemanticController to) {
        LinkGroup value;
        if (links.TryGetValue(new KeyValuePair<SemanticController, SemanticController>(from, to), out value))
            return value;
        else
            return emptyLG;
    }

    LinkGroup emptyLG; // Do not set outside of Awake..

    // INIT Functions;
    void Awake() {
        emptyLG = Items.NewLinkGroup("emptyLG");
        emptyLG.transform.SetParent(transform, false);
    }

    public void LoadLinkagesFromAST(ProgramSemanticController psc) {
        //connect function calls to functions
        foreach (var dependency in psc.MainFunction.Deps)
            LinkCallToIOorVar(dependency);

        // Link inter-function Calls and vars;
        foreach (ObjectSemanticController obj in psc.Objects)
            foreach (FunctionDeclSemanticController fsc in obj.Functions)
                foreach (var dependency in fsc.Deps)
                    LinkCallToIOorVar(dependency);

        // Link inter-function Calls for zero arg??;
        foreach (ObjectSemanticController obj in psc.Objects)
            foreach (FunctionDeclSemanticController fsc in obj.Functions)
                LinkInterFunction(fsc.Expr);

        UpdateAllLinks();
    }

    void LinkInterFunction(ExprSemanticController parent) {
        if (parent is ExprLetSemanticController) {
            var cast = parent as ExprLetSemanticController;
            // continue thru expressions and bindings;
            LinkInterFunction(cast.Expr);
            foreach (var binding in cast.Bindings)
                LinkInterFunction(binding.Value);
        }
        else if (parent is ExprListSemanticController) {
            var cast = parent as ExprListSemanticController;
            for (int i = 1; i < cast.Children.Count; ++i) {
                //continue thru parent's children
                LinkInterFunction(cast.Children[i]);
            }
        }
        else if (parent is ExprVarSemanticController) {
            ExprVarSemanticController exVrSem = (ExprVarSemanticController)parent;
            if (exVrSem.GetComponent<CallFunct>() && exVrSem.Source.GetComponent<FunctCont>()) {
                // Link Call to ExprVar;
                CallFunct callF = exVrSem.GetComponent<CallFunct>();
                callF.name = "CALL:" + exVrSem.Source.name.ToString();
                //   callF.label.text = callF.name;

                LinkGroup linkG = Items.NewLinkGroup("LinkGroup");
                linkG.transform.SetParent(callF.GetIOFunct().parentFunctCont.transform, false);
                linkG.name = "linkGroupCIO";

                linkG.LinkCallToIO(callF, exVrSem.Source.GetComponent<FunctCont>().ioFunct);
                linkG.drawn = true;
                links.Add(new KeyValuePair<SemanticController, SemanticController>(exVrSem, exVrSem.Source), linkG);
            }
        }
    }

    void LinkCallToIOorVar(KeyValuePair<SemanticController, SemanticController> dependency) {
        LinkGroup linkG = Items.NewLinkGroup("LinkGroup");
        linkG.twoWay = true;

        if (dependency.Value is FunctionDeclSemanticController) {
            linkG.transform.SetParent(dependency.Key.GetComponent<CallFunct>().GetIOFunct().parentFunctCont.transform, false);
            linkG.LinkCallToIO(dependency.Key.GetComponent<CallFunct>(), dependency.Value.GetComponent<FunctCont>().ioFunct);
            linkG.drawn = true;
            links.Add(new KeyValuePair<SemanticController, SemanticController>(dependency.Key, dependency.Value), linkG);
        }
        else {
            linkG.transform.SetParent(dependency.Key.transform, false);
            linkG.name = "linkGroupVarDecl";

            linkG.LinkCallToVal(dependency.Value.GetComponent<CallFunct>(), dependency.Key.GetComponent<HoldFunct>());
            linkG.drawn = true;
            links.Add(new KeyValuePair<SemanticController, SemanticController>(dependency.Key, dependency.Value), linkG);
        }
    }

    public void Highlight(FunctCont fc, int state) {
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

        int reState = state;
        if (reState == 3)
            reState = 1;

        foreach (CallFunct callF in fc.callList) {
            // (de)highlight each callF escLG in FC;
            if (callF.myEscLG)
                if (callF.myEscLG.gameObject.activeInHierarchy) {
                    callF.myEscLG.Establish();
                    callF.myEscLG.StartCoroutine(callF.myEscLG.SetState(reState, Settings.countDown));
                    if (reState > 1)
                        callF.myEscLG.StartCoroutine(callF.myEscLG.Blink());
                    else
                        callF.myEscLG.Clear();
                }

            // (de)highlight recIO;
            if (callF.receiverIO) {
                if (!callF.receiverIO.parentFunctCont.inactive)
                    callF.receiverIO.parentFunctCont.SetState(reState, Settings.countDown);
                else if (reState == 1)
                    callF.receiverIO.parentFunctCont.SetState(3, Settings.countDown);
                else
                    callF.receiverIO.parentFunctCont.SetState(reState, Settings.countDown);
            }
        }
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
            if (pair.Value.gameObject.activeInHierarchy)
                pair.Value.StartCoroutine(pair.Value.UpdateLinks());

    }

}