using System.Collections.Generic;
using Function;
using Object;
using Parser;
using Parser.Expr;
using UnityEngine;

/* Link Controller
 * Interface for mapping new links between functions to execution thread;
 *
 */


namespace Links
{
    public class LinkController : MonoBehaviour
    {
        // Persistent Objects;
        public Dictionary<KeyValuePair<SemanticController, SemanticController>, LinkGroup> links = new();

        public LinkGroup Links(SemanticController from, SemanticController to)
        {
            LinkGroup value;
            if (links.TryGetValue(new KeyValuePair<SemanticController, SemanticController>(from, to), out value))
                return value;
            return emptyLG;
        }

        LinkGroup emptyLG; // Do not set outside of Awake..

        // INIT Functions;
        void Awake()
        {
            emptyLG = Items.Items.NewLinkGroup("emptyLG");
            emptyLG.transform.SetParent(transform, false);
        }

        public void LoadLinkagesFromAST(ProgramSC psc)
        {
            //connect function calls to functions
            foreach (var dependency in psc.MainFunction.Deps)
                LinkCallToIOorVar(dependency);

            // Link inter-function Calls and vars;
            foreach (ObjectSC obj in psc.Objects)
            foreach (FunctionDeclSC fsc in obj.Functions)
            foreach (var dependency in fsc.Deps)
                LinkCallToIOorVar(dependency);

            // Link inter-function Calls for zero arg??;
            foreach (ObjectSC obj in psc.Objects)
            foreach (FunctionDeclSC fsc in obj.Functions)
                LinkInterFunction(fsc.Expr);

            UpdateAllLinks();
        }

        void LinkInterFunction(ExprSC parent)
        {
            if (parent is ExprLetSC sc)
            {
                // continue thru expressions and bindings;
                LinkInterFunction(sc.Expr);
                foreach (var binding in sc.Bindings)
                    LinkInterFunction(binding.Value);
            }
            else if (parent is ExprListSC cast)
            {
                for (int i = 1; i < cast.Children.Count; ++i)
                {
                    //continue thru parent's children
                    LinkInterFunction(cast.Children[i]);
                }
            }
            else if (parent is ExprVarSC exVrSem)
            {
                if (exVrSem.GetComponent<CallGC>() && exVrSem.Source.GetComponent<FunctionDeclGC>())
                {
                    // Link Call to ExprVar;
                    CallGC callF = exVrSem.GetComponent<CallGC>();
                    callF.name = "CALL:" + exVrSem.Source.name;
                    //   callF.label.text = callF.name;

                    LinkGroup linkG = Items.Items.NewLinkGroup("LinkGroup");
                    linkG.transform.SetParent(callF.ioFunct.parentFDGC.transform, false);
                    linkG.name = "linkGroupCIO";

                    linkG.LinkCallToIO(callF, exVrSem.Source.GetComponent<FunctionDeclGC>().ioFunct);
                    linkG.drawn = true;
                    links.Add(new KeyValuePair<SemanticController, SemanticController>(exVrSem, exVrSem.Source), linkG);
                }
            }
        }

        void LinkCallToIOorVar(KeyValuePair<SemanticController, SemanticController> dependency)
        {
            LinkGroup linkG = Items.Items.NewLinkGroup("LinkGroup");

            if (dependency.Value is FunctionDeclSC)
            {
                linkG.twoWay = true;
                linkG.transform.SetParent(dependency.Key.GetComponent<CallGC>().ioFunct.parentFDGC.transform, false);
                linkG.LinkCallToIO(dependency.Key.GetComponent<CallGC>(),
                    dependency.Value.GetComponent<FunctionDeclGC>().ioFunct);
                linkG.drawn = true;
                links.Add(new KeyValuePair<SemanticController, SemanticController>(dependency.Key, dependency.Value),
                    linkG);
            }
            else
            {
                linkG.transform.SetParent(dependency.Key.transform, false);
                linkG.name = "linkGroupVarDecl";

                linkG.LinkCallToVal(dependency.Value.GetComponent<CallGC>(), dependency.Key.GetComponent<ValDeclGC>());
                linkG.drawn = true;
                links.Add(new KeyValuePair<SemanticController, SemanticController>(dependency.Key, dependency.Value),
                    linkG);
            }
        }

        //void RecursiveToggleFunctionDeclGCLinks(SemanticController prev, ExprSC e, bool t) {
        //    if (e is ExprListSC) {
        //        ExprListSC cast = (ExprListSC)e;
        //        for (int i = 1; i < cast.Children.Count; ++i) {
        //            RecursiveToggleFunctionDeclGCLinks(cast, cast.Children[i], t);
        //        }
        //    } else if (e is ExprLetSC) {
        //        ExprLetSC cast = (ExprLetSC)e;
        //        foreach (var binding in cast.Bindings) { 
        //            RecursiveToggleFunctionDeclGCLinks(binding.Value, cast.Expr, t);
        //        }
        //    }

        //    Links(prev, e).enabled = t;
        //}

        //public void ToggleFunctionDeclGCLinks(FunctionDeclSC f, bool on) {
        //    RecursiveToggleFunctionDeclGCLinks(f, f.Expr, on);
        //}

        // UPDATE;

        public void UpdateAllLinks()
        {
            foreach (var pair in links)
                if (pair.Value.gameObject.activeInHierarchy)
                    pair.Value.StartCoroutine(pair.Value.UpdateLinks());
        }
    }
}