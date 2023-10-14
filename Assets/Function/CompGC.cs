using System;
using System.Collections;
using Links;
using Parser.Expr.Library;
using UnityEngine;
using Vector;
using Comparer = Function.Machine.Comparer;

namespace Function
{
    public class CompGC : ExprListGC
    {
        // Persistent Objects;
        Comparer comparer;

        // Comparing Vars;
        DataVec data1;
        DataVec data2;
        int answer = -3;
        Trit compTrit1;
        Trit compTrit2;
        int compLevel;

        // Calibration Vars;
        float varD1 = 15f * Settings.globalScale;

        // Skeleton Vars;
        float x1;
        float x3;
        float y1;
        float y2;

        // INIT Functions;
        public CompGC()
        {
            backType = 3;
            x1 = varD1 * .5f * Mathf.Sqrt(2f);
            y1 = -varD1 * .5f * Mathf.Sqrt(2f);
            y2 = -varD1 * Mathf.Sqrt(2f);
            x3 = x1 * 2f;
        }

        protected override void BuildWPsAndLinks()
        {
            float dropD = 10f * Settings.globalScale;
            // add waypoints;

            returnWP.Build();
            returnWP.homePos = new Vector3(0f, wayH, 0f);
            returnWP.transform.localPosition = returnWP.homePos;

            // point for LHS Comp;
            inputWPs[0].Build();
            inputWPs[0].homePos = new Vector3(-x3, wayH, y1);
            inputWPs[0].transform.localPosition = inputWPs[0].homePos;

            // point for RHS Comp;
            inputWPs[1].Build();
            inputWPs[1].homePos = new Vector3(x3, wayH, y1);
            inputWPs[1].transform.localPosition = inputWPs[1].homePos;

            AddWaypoint(Items.Items.NewWaypoint(false, "O", false), new Vector3(-x1, 0f, y1), "O"); // point for LHS path;
            AddWaypoint(Items.Items.NewWaypoint(false, "O", false), new Vector3(x1, 0f, y1), "O"); // point for RHS path;

            // point for LHS input;
            inputWPs[2].Build();
            inputWPs[2].homePos = new Vector3(-x1, wayH, y1 - dropD);
            inputWPs[2].transform.localPosition = inputWPs[2].homePos;

            // point for Equal input;
            inputWPs[3].Build();
            inputWPs[3].homePos = new Vector3(0f, wayH, y2);
            inputWPs[3].transform.localPosition = inputWPs[3].homePos;

            // point for RHS input;
            inputWPs[4].Build();
            inputWPs[4].homePos = new Vector3(x1, wayH, y1 - dropD);
            inputWPs[4].transform.localPosition = inputWPs[4].homePos;

            // 0 center -> left;
            StraightLink intLink = Items.Items.NewStraightLink(routingWPs[0], returnWP, wpsAndLinksGO.transform);
            internalLinks.Add(intLink);
            intLink.Show(false, false);

            // 1 center -> right;
            intLink = Items.Items.NewStraightLink(routingWPs[1], returnWP, wpsAndLinksGO.transform);
            internalLinks.Add(intLink);
            intLink.Show(false, false);

            // 2 left -> inp0;
            intLink = Items.Items.NewStraightLink(inputWPs[0], routingWPs[0], wpsAndLinksGO.transform);
            internalLinks.Add(intLink);
            intLink.Show(false, false);

            // 3 left -> inp2;
            intLink = Items.Items.NewStraightLink(inputWPs[2], routingWPs[0], wpsAndLinksGO.transform);
            internalLinks.Add(intLink);
            if (inputWPs[2].GetComponent<EmptyList>())
                intLink.Show(false, false);

            // 4 right -> inp1;
            intLink = Items.Items.NewStraightLink(inputWPs[1], routingWPs[1], wpsAndLinksGO.transform);
            internalLinks.Add(intLink);
            intLink.Show(false, false);

            // 5 right -> inp3;
            intLink = Items.Items.NewStraightLink(inputWPs[3], returnWP, wpsAndLinksGO.transform);
            internalLinks.Add(intLink);
            intLink.Show(false, false);

            // 6 center -> low center;
            intLink = Items.Items.NewStraightLink(inputWPs[4], routingWPs[1], wpsAndLinksGO.transform);
            internalLinks.Add(intLink);
            if (inputWPs[4].GetComponent<EmptyList>())
                intLink.Show(false, false);

            returnWP.Show(true, false);
        }

        public override void DrawMachinery()
        {
            // COMPARER;
            GameObject comparerGO = new()
            {
                name = "Comparer"
            };
            comparerGO.transform.SetParent(baseGO.transform, false);
            comparer = comparerGO.AddComponent<Comparer>();
            comparer.DrawComparer(routingWPs[0].transform.localPosition.x, inputWPs[0].transform.localPosition.x,
                machThick);
            comparer.transform.localPosition = new Vector3(inputWPs[0].transform.localPosition.x, 0f,
                inputWPs[0].transform.localPosition.z);

            OpList.Add(comparer.topEq);
            OpList.Add(comparer.botEq);

            machineModels.Add(comparer.ring1);
            machineModels.Add(comparer.ring2);
            machineModels.Add(comparer.eqBack);

            base.DrawMachinery();
        }

        // ACTION Functions;
        public override IEnumerator GraphicalSolve(params int[] values)
        {
            //if (!called)
            //    StartCoroutine(Cycle());
            //called = true;
            StartCoroutine(SetState(2, Settings.realCountDown));
            yield return null;
            //SetColor()
        }

        public override IEnumerator GraphicalReturn(params int[] values)
        {
            if (Settings.ExplodeTrits)
            {
                // int passCD = System.Convert.ToInt16((float)(Settings.countDown) * .5f);

                CompSC compSem = GetComponent<CompSC>();

                data1 = Items.Items.NewData(new GameObject(), compSem.c1);
                data2 = Items.Items.NewData(new GameObject(), compSem.c2);

                compLevel = 0;
                compTrit1 = data1.tritArr[compLevel];
                compTrit2 = data2.tritArr[compLevel];

                Comparer(Convert.ToInt16(Settings.countDown * .5f));
            }

            yield return null;
        }

        public void OpenChannel(int passAnswer)
        {
            int channel = 4;
            switch (passAnswer)
            {
                case -1: // left;
                    channel = 2;
                    break;
                case 1: // right;
                    channel = 3;
                    break;
                default: // equal;
                    channel = 4;
                    break;
            }

            // "OPEN" winning channel to send var through;
            if (inputWPs[channel].childFunct)
            {
                if (inputWPs[channel].childFunct.GetComponent<ExprListGC>())
                {
                    //inputWPs[channel].childFunct.GetComponent<ExprListGC>().HoldChildren(false);
                    inputWPs[channel].childFunct = null;
                }
            }


            cycler = StartCoroutine(Cycle());
        }

        void Comparer(int passCD)
        {
            // Compare current level of trits and raise to next level until top;
            answer = comparer.Compare(compTrit1, compTrit2);

            compLevel++;
            if (compLevel == data1.tritArr.Count || compLevel == data2.tritArr.Count)
            {
                // last bit in comp process;
                if (compLevel == data1.tritArr.Count && compLevel != data2.tritArr.Count)
                {
                    // left side is larger;
                    comparer.ring1.rend.material.color = Settings.onColor;
                    answer = -1;
                }
                else if (compLevel != data1.tritArr.Count && compLevel == data2.tritArr.Count)
                {
                    // right side is larger;
                    comparer.ring2.rend.material.color = Settings.onColor;
                    answer = 1;
                }
                else
                {
                    // equal;
                    comparer.ring1.rend.material.color = Settings.onColor;
                    comparer.ring2.rend.material.color = Settings.onColor;
                    comparer.eqBack.rend.material.color = Settings.onColor;
                }

                comparer.SetEq(answer);
                OpenChannel(answer);
                return;
            }

            // raise level of Comparer;
            if (data1.tritArr.Count > compLevel && data2.tritArr.Count > compLevel)
            {
                compTrit1 = data1.tritArr[compLevel];
                compTrit2 = data2.tritArr[compLevel];
                StartCoroutine(Rise(passCD));
            }
        }

        public override void Select(bool select)
        {
            base.Select(select);
        }

        // ANIMATION Functions;
        IEnumerator Rise(int passCD)
        {
            // animate;
            for (int ii = passCD; ii > 1; ii--)
            {
                comparer.transform.position = Vector3.Lerp(comparer.transform.position, compTrit1.transform.position,
                    (float)(passCD - ii) / passCD);
                // yield return new WaitForFixedUpdate();
                yield return null;
            }

            // on complete: comp next level;
            comparer.transform.position = compTrit1.transform.position;
            Comparer(passCD);
        }
    }
}