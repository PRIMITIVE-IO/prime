using System.Collections;
using System.Collections.Generic;
using Function.Machine;
using Items;
using Links;
using Parser.Expr;
using UnityEngine;

/* FUNCTION is base class for all function types;
 * Extends from Monad;
 * Extended by: IO, Call, Hold, Comp, Add, Mult, etc..;
 * ExprListGC has base geometry and "machine" geometry for animation purposes;
 * ExprListGC functions include solve, return, and integration functions;
 */

namespace Function
{
    public abstract class ExprListGC : Monad
    {
        // Persistent Objects;
        // Objects that build function;

        protected List<Polygon> outlineModels = new(); // container of outline models in funct for lighting;
        public List<Polygon> backModels = new(); // container for back models;
        protected List<Polygon> OpList = new(); // container of operation gameobjects;
        public List<Polygon> machineModels = new(); // container of machinery models;
        public List<StraightLink> internalLinks = new();
        public List<StraightLink> shiftLinks = new();

        public Stack<GameObject> Clones = new();
        protected GameObject CloneParent;
        protected GameObject baseGO;

        // Inside function;    
        public List<Waypoint> routingWPs = new(); // list of routing waypoints (paths inside of function);

        // State Vars;
        public bool Hold = true;
        public int state = 1;
        public int backType;
        bool cycling;
        public Coroutine cycler;
        public bool reset;

        // Calibration Vars;
        protected float LW = .5f * Settings.globalScale;
        protected float stackD = 1f * Settings.globalScale;
        public static float machThick = .5f * Settings.globalScale;

        public Color[] outlineColorList = new Color[5]
            { Settings.noColor, Settings.outOffColor, Settings.onColor, Settings.dimColor, Settings.errorColor };

        public Color[] backColorList = new Color[5]
            { Settings.noColor, Settings.backOffColor, Settings.backOnColor, Settings.dimColor, Settings.errorColor };

        public Color[] machColorList = new Color[5]
            { Settings.noColor, Settings.offColor, Settings.backOnColor, Settings.dimColor, Settings.errorColor };

        // INIT Functions;
        public override void Build()
        {
            built = true;
            InitContGOs();
            BuildWPsAndLinks();
            DrawBase();
            DrawMachinery();
            StartCoroutine(SetState(1, 0));
        }

        public override void Dstroy()
        {
            foreach (Link link in shiftLinks)
                link.AutoDestroy();
            foreach (Link link in internalLinks)
                link.AutoDestroy();

            base.Dstroy();
            Destroy(baseGO);
            Destroy(CloneParent);

            baseGO = null;
            CloneParent = null;

            if (!GetComponent<CallGC>())
                routingWPs.Clear();

            myReturnLGs.Clear();
            mySendLGs.Clear();

            outlineModels.Clear();
            backModels.Clear();
            OpList.Clear();
            machineModels.Clear();
            internalLinks.Clear();
            shiftLinks.Clear();
            Clones.Clear();
        }

        protected void InitContGOs()
        {
            baseGO = new GameObject
            {
                name = "Base"
            };
            baseGO.transform.SetParent(transform, false);

            wpsAndLinksGO = new GameObject
            {
                name = "WaypointsAndLinks"
            };
            wpsAndLinksGO.transform.SetParent(transform, false);

            CloneParent = new GameObject();
            CloneParent.transform.SetParent(transform, false);
            CloneParent.name = "clones";
        }

        public virtual void DrawBase()
        {
            // gets overridden by Hold;
            Back back = null;
            GameObject backGO = null;
            if (backType == 0)
                backGO = Instantiate(Shapes.Circ);
            else if (backType == 2)
                backGO = Instantiate(Shapes.BackTwo);
            else if (backType == 3)
                backGO = Instantiate(Shapes.CompBack);
            else if (backType == 4)
                backGO = Instantiate(Shapes.CallBack);

            back = backGO.GetComponent<Back>();
            boundingBox = back.boundingBox;
            boundingBox.transform.SetParent(baseGO.transform, false);

            foreach (Polygon outline in back.outlines)
            {
                outline.transform.SetParent(baseGO.transform, false);
                outline.colorList = outlineColorList;
                outlineModels.Add(outline);
            }

            foreach (Polygon flatBase in back.flatBases)
            {
                flatBase.transform.SetParent(baseGO.transform, false);
                flatBase.colorList = backColorList;
                backModels.Add(flatBase);
            }

            if (backType == 3)
            {
                back.flatBases[0].transform.Translate(Vector3.back * LW * .5f);
                back.flatBases[1].transform.localPosition = new Vector3(LW, 0f, -LW * .5f);
                back.flatBases[2].transform.localPosition = new Vector3(-LW, 0f, -LW * .5f);
            }

            Destroy(backGO);
        }

        public virtual void DrawMachinery()
        {
            // init colors of machine models;
            SetStates(machineModels, 1, 0);
        }

        // ACTION Functions;
        public override IEnumerator GraphicalSolve(params int[] values)
        {
            //
            StartCoroutine(SetState(2, Settings.realCountDown));
            //DataVec dV = inputWPs[0].GetComponent<DataVec>();

            //inputWPs[0].mySendLinks[0].SendAB()


            yield return null;
        }

        public override IEnumerator GraphicalReturn(params int[] values)
        {
            yield return null;
        }

        public override IEnumerator GraphicalError()
        {
            if (built)
                yield return StartCoroutine(SetState(4, 0));
            else
                yield return ioFunct.StartCoroutine(ioFunct.GraphicalError());
        }

        public virtual void SmartReturn()
        {
            //  ExprSC esc = GetComponent<ExprSC>();

            // base return function ensures that final var0 gets moved to parent function;
            StartCoroutine(SetState(0, Settings.realCountDown));
        }

        public virtual void SmartClone()
        {
            GameObject modelClone = Instantiate(baseGO);
            modelClone.transform.SetParent(CloneParent.transform, false);
            float offset = 0f;
            if (!Settings.vrMode)
                offset = 1f * Settings.globalScale;
            if (Clones.Count > 0)
                modelClone.transform.position = new Vector3(Clones.Peek().transform.position.x + offset,
                    Clones.Peek().transform.position.y + stackD, Clones.Peek().transform.position.z + offset);
            else
                modelClone.transform.position = new Vector3(baseGO.transform.position.x + offset,
                    baseGO.transform.position.y + stackD, baseGO.transform.position.z + offset);

            Clones.Push(modelClone);
        }

        public virtual void SmartDestroy()
        {
            if (Clones.Count > 0)
                Destroy(Clones.Pop());
        }

        public override void AddWaypoint(Waypoint passWay, Vector3 position, string wayType)
        {
            base.AddWaypoint(passWay, position, wayType);

            if (wayType == "O")
                routingWPs.Add(passWay);
        }

        public virtual void Select(bool select)
        {
            int newState = 1;
            if (select)
                newState = 2;

            if (baseF)
                StartCoroutine(SetState(newState, Settings.countDown)); // only highlight if base function;
        }

        public virtual IEnumerator SetState(int passState, int passCD)
        {
            state = passState;

            SetStates(outlineModels, state, passCD);
            SetStates(backModels, state, passCD);
            SetStates(OpList, state, passCD);

            if (state == 4)
                StartCoroutine(Cycle());

            // wait loop;
            for (int ii = passCD; ii > 0; ii--)
                yield return null;
        }

        protected void Discharge(int passCD)
        {
            foreach (Polygon poly in machineModels)
            {
                poly.SetState(2, 0);
                poly.SetState(1, passCD);
            }
        }

        // ANIMATION Functions;
        public override void Exploder(float lerp)
        {
            // either move function to "home position" in overall function / or local zero;
            foreach (Waypoint inpWP in inputWPs)
            {
                if (exp)
                    inpWP.MoveTo(Vector3.Lerp(inpWP.transform.localPosition, inpWP.homePos, lerp));
                else
                    inpWP.MoveTo(Vector3.Lerp(inpWP.transform.localPosition, Vector3.zero, lerp));
            }

            foreach (Waypoint rouWP in routingWPs)
            {
                if (exp)
                    rouWP.MoveTo(Vector3.Lerp(rouWP.transform.localPosition, rouWP.homePos, lerp));
                else
                    rouWP.MoveTo(Vector3.Lerp(rouWP.transform.localPosition, Vector3.zero, lerp));
            }
        }

        protected void SetStates(List<Polygon> passPolyList, int passState, int passCD)
        {
            foreach (Polygon poly in passPolyList)
                poly.SetState(passState, passCD);
        }

        public void ResetColors()
        {
            outlineColorList = new Color[5]
                { Settings.noColor, Settings.outOffColor, Settings.onColor, Settings.dimColor, Settings.errorColor };
            backColorList = new Color[5]
                { Settings.noColor, Settings.backOffColor, Settings.backOnColor, Settings.dimColor, Settings.errorColor };
            machColorList = new Color[5]
                { Settings.noColor, Settings.offColor, Settings.backOnColor, Settings.dimColor, Settings.errorColor };

            foreach (Polygon poly in outlineModels)
                poly.colorList = outlineColorList;
            foreach (Polygon poly in backModels)
                poly.colorList = backColorList;
            foreach (Polygon poly in machineModels)
                poly.colorList = machColorList;
            foreach (Polygon poly in OpList)
            {
                poly.colorList = backColorList;
                if (name == "MULT" || name == "MOD")
                {
                    poly.colorList[1] = machColorList[1];
                    poly.colorList[2] = machColorList[1];
                }
            }

            SetStates(outlineModels, state, 0);
            SetStates(backModels, state, 0);
            SetStates(machineModels, state, 0);
            SetStates(OpList, state, 0);
        }

        public void DullOutline()
        {
            SetStates(outlineModels, 1, 0);
        }

        public IEnumerator Cycle()
        {
            // toggle between on color and 1/2 off color to display "waiting" state;
            cycling = true;
            int cycCD = Settings.cycleCD;
            foreach (Polygon poly in backModels)
                poly.colorList[3] = Color.Lerp(backColorList[1], backColorList[2], .5f);

            // animate to mid color;
            SetStates(backModels, 3, cycCD);
            for (int ii = cycCD; ii > 0; ii--)
                yield return null;

            // animate to on color;
            SetStates(backModels, 1, cycCD);
            for (int jj = cycCD; jj > 0; jj--)
                yield return null;

            SetStates(backModels, 1, 0);

            // restart cycle;
            if (cycling)
                cycler = StartCoroutine(Cycle());
        }

        public void StopCycle()
        {
            if (cycling)
            {
                StopCoroutine(cycler);
                cycler = null;
                cycling = false;
            }
        }

        // REFERENCE Functions;
        public int GetChildInd(Monad passMon)
        {
            foreach (Waypoint wp in inputWPs)
                if (passMon == wp.childFunct)
                    return inputWPs.IndexOf(wp);

            return -1;
        }

        protected override void BuildWPsAndLinks()
        {
            // Type 2 backs;
            returnWP.Build();
            returnWP.homePos = new Vector3(0f, wayH, 0f);
            returnWP.transform.localPosition = returnWP.homePos;

            inputWPs[0].Build();
            inputWPs[0].homePos = new Vector3(0f, wayH, 0f);
            inputWPs[0].transform.localPosition = inputWPs[0].homePos;

            inputWPs[1].Build();
            inputWPs[1].homePos = new Vector3(0f, wayH, -Settings.varD1);
            inputWPs[1].transform.localPosition = inputWPs[1].homePos;

            StraightLink sL = Items.Items.NewStraightLink(inputWPs[1], returnWP, wpsAndLinksGO.transform);
            internalLinks.Add(sL);
            sL.Show(false, false);

            sL = Items.Items.NewStraightLink(returnWP, inputWPs[0], wpsAndLinksGO.transform);
            shiftLinks.Add(sL);
            sL.Show(false, false);
        }

        public void CombSelfAndChildren()
        {
            // recurse down;
            ExprListSC exprListSC = GetComponent<ExprListSC>();
            ExprListGC childGC;
            foreach (ExprSC child in exprListSC.Children)
            {
                if (child.GetComponent<ExprListGC>())
                {
                    childGC = child.GetComponent<ExprListGC>();
                    childGC.CombSelfAndChildren();
                }
            }

            // bubble against siblings;
            if (transform.parent.GetComponent<ExprListSC>())
            {
                ExprListSC parent = transform.parent.GetComponent<ExprListSC>();
                ExprSC sibling;
                ExprListGC siblingELGC;
                for (int ii = 0; ii < parent.Children.Count; ii++)
                {
                    sibling = parent.Children[ii];
                    if (sibling != GetComponent<ExprSC>() && sibling.GetComponent<ExprListGC>())
                    {
                        siblingELGC = sibling.GetComponent<ExprListGC>();
                        while (Collides(siblingELGC))
                        {
                            if (parent.transform.InverseTransformPoint(sibling.transform.position).x <
                                parent.transform.InverseTransformPoint(transform.position).x)
                            {
                                sibling.transform.Translate(Vector3.left * 5f * Settings.globalScale);
                                transform.Translate(Vector3.right * 5f * Settings.globalScale);
                            }
                            else
                            {
                                sibling.transform.Translate(Vector3.right * 5f * Settings.globalScale);
                                transform.Translate(Vector3.left * 5f * Settings.globalScale);
                            }

                            sibling.transform.Translate(Vector3.back * 2f * Settings.globalScale);
                            transform.Translate(Vector3.back * 2f * Settings.globalScale);
                        }

                        siblingELGC.localHomePos = sibling.transform.localPosition;
                        localHomePos = transform.localPosition;
                    }
                }
            }
        }

        bool Collides(ExprListGC elGC2)
        {
            if (boundingBox.Collides(elGC2.boundingBox))
                return true;

            List<ExprListGC> children1 = new List<ExprListGC>();
            List<ExprListGC> children2 = new List<ExprListGC>();
            AddChildrenToList(ref children1);
            elGC2.AddChildrenToList(ref children2);

            foreach (ExprListGC el1 in children1)
            foreach (ExprListGC el2 in children2)
                if (el1.boundingBox.Collides(el2.boundingBox))
                    return true;
            return false;
        }

        protected void AddChildrenToList(ref List<ExprListGC> passList)
        {
            passList.Add(this);
            ExprListSC elSC = GetComponent<ExprListSC>();
            foreach (ExprSC eSC in GetComponent<ExprListSC>().Children)
                if (eSC.GetComponent<ExprListGC>())
                    eSC.GetComponent<ExprListGC>().AddChildrenToList(ref passList);
        }
    }
}