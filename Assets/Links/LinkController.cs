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
        if (links.TryGetValue(new KeyValuePair<SemanticController, SemanticController>(from, to), out value)) {
            return value;
        }
        else {
            return emptyLG;
        }
    }

    LinkGroup linkG;

    // Do not set outside of Awake..
    LinkGroup emptyLG;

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

#warning this will not work if I have a plain old variable. like (f [x] x). also breaks for let within a let. I think.
    void LinkBindingsAndParams(SemanticController from, ExprListSemanticController to, LinkGroup parent) {
        List<string> lst = to.VariablesNeededByThis();

        Function toFunct = to.GetComponent<Function>();

        if (from is FunctionDeclSemanticController) {
            var cast = from as FunctionDeclSemanticController;

            FunctCont fc = cast.GetComponent<FunctCont>();

            for (int s = 0; s < lst.Count; ++s) {
                if (cast.Parameters.Contains(lst[s])) {
                    int i = cast.Parameters.IndexOf(lst[s]);

                    string asfdsflkj = lst[s] + "->" + to.ToString();
                    parent.AddSubPath(asfdsflkj, fc.ioFunct.inputWPs[i + 1], fc.ioFunct.routingWPs[0], toFunct.inputWPs[s]);
                }
            }
        } else if (from is ExprLetSemanticController) {

            var cast = from as ExprLetSemanticController;

            foreach (var v in cast.Bindings) {

                if (v.Value is ExprListSemanticController && !(v.Value is EmptyList)) {

                    Function fFunct = v.Value.GetComponent<Function>();

                    List<string> bindings = new List<string>();
                    foreach (var binding in cast.Bindings) {
                        bindings.Add(binding.Key);
                    }

                    for (int s = 0; s < lst.Count; ++s) {
                        if (cast.Bindings.ContainsKey(lst[s])) {

                            string sadf = lst[s] + "->" + to.ToString();
                            parent.AddSubPath(sadf, fFunct.returnWP, toFunct.inputWPs[s]);
                        }
                    }

                } else if (v.Value is ExprLiteralSemanticController) {
#warning not drawing link because I don't know how
                } else {
                    throw new System.NotImplementedException();
                }
            }
        } else {
            throw new System.NotImplementedException();
        }

        
        for (int i = 1; i < to.Children.Count; ++i) {
            if (to.Children[i] is ExprListSemanticController)
                LinkBindingsAndParams(from, (ExprListSemanticController)to.Children[i], parent);
        }
        
    }

    // ACTION Functions;
    void LinkInsides(SemanticController from, SemanticController to) {
        //note: LinkInsides doesn't really work, yet.
        if (to is ExprLetSemanticController) {
            ExprLetSemanticController cast = (ExprLetSemanticController)to;

            foreach (var binding in cast.Bindings) {
                LinkInsides(from, binding.Value);
            }
            LinkInsides(from, cast.Expr);

            GameObject groupGO = new GameObject();
            groupGO.name = "group";
            groupGO.transform.parent = transform;
            linkG = groupGO.AddComponent<LinkGroup>();

#warning unssafe. 
            LinkBindingsAndParams(cast, (ExprListSemanticController)cast.Expr, linkG);

            links.Add(new KeyValuePair<SemanticController, SemanticController>(to, cast.Expr), linkG);

        } else if (to is ExprListSemanticController && !(to is EmptyList)) {
            GameObject groupGO = new GameObject();
            groupGO.name = "group";
            groupGO.transform.parent = transform;
            linkG = groupGO.AddComponent<LinkGroup>();

            if (from is FunctionDeclSemanticController) {
                //linkG.Add(fromFunct.ioFunct.returnWP);

                LinkBindingsAndParams(from, (ExprListSemanticController)to, linkG);


            } else if (from is ExprLetSemanticController) {
                //var kcast = from as ExprLetSemanticController;
            } else {
                Function fromFunct = from.GetComponent<Function>();
                linkG.Add(fromFunct.returnWP);

                Function toFunct = to.GetComponent<Function>();

                if (from.name == "COMP") {
                    CompFunct fromComp = from.GetComponent<CompFunct>();
                    int wayIndx = fromComp.GetChildInd(to.GetComponent<Monad>());// toFunct.inputWPs.IndexOf(waypoints[1]);
                    if (wayIndx == 0 || wayIndx == 2)
                        linkG.Add(fromComp.routingWPs[0]); //LHS link needs to go through LHS path and then to 0;
                    else if (wayIndx == 1 || wayIndx == 3)
                        linkG.Add(fromComp.routingWPs[1]); //RHS link needs to go through RHS path and then to 0;                    
                }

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

        linkG.LinkCallToIO(dependency.Key.GetComponent<CallFunct>(), dependency.Value.GetComponent<FunctCont>());
        linkG.drawn = true;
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

    public void FixedUpdate() {
        foreach (var pair in links) 
            pair.Value.StartCoroutine(pair.Value.UpdateLinks());
    }

}