using System;
using System.Collections;
using System.Collections.Generic;
using Function;
using Links;
using Object;
using Parser;
using Parser.Expr;
using UnityEngine;
using Vector;

public class ProgramSC : SemanticController
{
    // Persistent Objects;
    public List<ObjectSC> Objects = new();
    public FunctionDeclSC MainFunction;
    public List<Breadcrumbs> ExecutionStack = new();
    public PrimeEnv primeEnv;
    public LinkController LC;
    public ProgramGC pgc;

    // state vars;
    public bool executing;

    // ACTION Functions;
    public IEnumerator Executor()
    {
        Breadcrumbs breadcrumbs = new();
        ExecutionStack.Add(breadcrumbs);
        executing = true;

        //multi threading commented out because it makes prime harder to debug.
        /*
        Thread t = new Thread(() => { program.Execute(breadcrumbs); });
        t.Start();

        //#warning this is a tiny tiny bit dangerous.
        Thread.Sleep(100);
        */

        breadcrumbs.NewClock();
        breadcrumbs.Clock.transform.SetParent(transform, false);
        breadcrumbs.Clock.transform.Translate(Vector3.up * 1f * Settings.globalScale);

        float r = ((ExecutionStack.Count - 1) * 3f + 20f) * Settings.globalScale;
        breadcrumbs.tickGO.transform.GetChild(0).Translate(Vector3.forward * (r - 3f * Settings.globalScale));
        breadcrumbs.endTickGO.transform.GetChild(0).Translate(Vector3.forward * (r - 3f * Settings.globalScale));

        // Run through entire program and create breadcrumb trail;
        bool completed = true;
        try
        {
            Execute(breadcrumbs);
        }
        catch
        {
            completed = false;

            // register error at end of timeline;
            breadcrumbs.SetErrorCondition();
        }

        breadcrumbs.LoadEvents(r);
        breadcrumbs.SetClock(r, true);

        // Animate every crumb that is attached to active object / or skip;
        int currCrumb;
        GraphicalController gC;
        for (breadcrumbs.crumb = 0; breadcrumbs.crumb < breadcrumbs.Count; ++breadcrumbs.crumb)
        {
            currCrumb = breadcrumbs.crumb;
            gC = breadcrumbs.Object(currCrumb).GetComponent<GraphicalController>();

            if (currCrumb > 0 && currCrumb == breadcrumbs.jumpPoint)
                if (GetComponent<ProgramGC>())
                    GetComponent<ProgramGC>().SyncClock();

            if (currCrumb >= breadcrumbs.jumpPoint)
                breadcrumbs.SetClock(r, false);

            if (gC && gC.isActiveAndEnabled && gC.built && !(gC.GetComponent<Idk>()) &&
                (currCrumb < breadcrumbs.Count - 1 || completed))
            {
                // Active -> determine level of repetition and speedramp animation accordingly;
                int depth = breadcrumbs.RecursiveDepths[breadcrumbs.crumb];

                // ramped speed;
                Settings.realCountDown = Convert.ToInt32(breadcrumbs.AnimationTime(currCrumb));
                primeEnv.MM.SetIPS();

                if (breadcrumbs.Tag(currCrumb) == Breadcrumbs.BType.Enter)
                {
                    gC.tally++;
                    if (currCrumb >= breadcrumbs.jumpPoint)
                    {
                        if (gC.tag == "LINKGROUP")
                        {
                            if (depth < 10)
                                yield return gC.StartCoroutine(gC.GraphicalSolve(breadcrumbs.Val(currCrumb)));
                        }
                        else
                            yield return gC.StartCoroutine(gC.GraphicalSolve(breadcrumbs.Val(currCrumb)));
                    }
                }
                else if (breadcrumbs.Tag(currCrumb) == Breadcrumbs.BType.Exit)
                {
                    gC.tally--;
                    if (currCrumb >= breadcrumbs.jumpPoint)
                    {
                        if (gC.tag == "EXPRLIST")
                        {
                            if (gC.GetComponent<ExprListGC>().Clones.Count > 0)
                                yield return gC.StartCoroutine(gC.GraphicalReturn(breadcrumbs.Val(currCrumb)));
                        }
                        else if (gC.tag == "LINKGROUP")
                        {
                            if (depth < 10)
                                yield return gC.StartCoroutine(gC.GraphicalReturn(breadcrumbs.Val(currCrumb)));
                        }
                        else if (gC.tag == "FUNCTDECL")
                        {
                            if (gC.GetComponent<FunctionDeclGC>().ioFunct.Clones.Count > 0)
                                yield return gC.StartCoroutine(gC.GraphicalReturn(breadcrumbs.Val(currCrumb)));
                        }
                        else
                            yield return gC.StartCoroutine(gC.GraphicalReturn(breadcrumbs.Val(currCrumb)));
                    }
                }
            }
            else if (currCrumb == breadcrumbs.Count - 1 && !completed)
                if (gC.gameObject.activeInHierarchy)
                    gC.StartCoroutine(gC.GraphicalError()); // error at end of breadcrub trail;
                else
                {
                    IOGC errIO = null;
                    if (gC.GetComponent<ExprListGC>())
                        errIO = gC.GetComponent<ExprListGC>().ioFunct;
                    else if (gC.GetComponent<LinkGroup>())
                        errIO = gC.GetComponent<LinkGroup>().parentIO;

                    errIO.StartCoroutine(errIO.GraphicalError());
                }
        }

        //not necessary to join threads
        //t.Join();
        yield return null;
        executing = false;
    }

    void Execute(Breadcrumbs breadcrumbs)
    {
        int i = MainFunction.Evaluate(null, breadcrumbs);
        Debug.Log(i);
    }
}