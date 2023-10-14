using System.Collections;
using Items;
using Links;
using UnityEngine;

/* VECTOR is base class for DataVec and ArrayVec;
 * Extends from Monad;
 */

namespace Vector
{
    public class Vector : Monad
    {
        // Persistent Vars;
        public Waypoint parentWay; // attach point for data or array;
        protected string labelText = "";
        protected TextBox textBox;
        protected bool labelShown;

        // State Vars;
        public bool selected;

        // Calibration Vars;
        public float exD = 1.5f * Settings.globalScale; // spacing between points;
        public float smallR = Settings.tritD;
        public float bigR = 2f * Settings.globalScale;


        public void ShowLabel(bool passShow)
        {
            labelShown = passShow;
            if (labelShown && !textBox)
            {
                // create label;
                textBox = Items.Items.NewText(labelText, false, 20, TextAnchor.MiddleLeft, true);
                textBox.transform.SetParent(transform, false);
            }
            else if (!labelShown && textBox)
            {
                Destroy(textBox.gameObject);
                textBox = null;
            }
        }

        // ACTION Functions;
        public override IEnumerator GraphicalError()
        {
            yield return null;
        }

        public override IEnumerator GraphicalSolve(params int[] values)
        {
            yield return null;
        }

        public override IEnumerator GraphicalReturn(params int[] values)
        {
            yield return null;
        }

        public void Toggle(bool passExp, int passCD)
        {
            // expand/collapse if change;
            if (passExp != exp)
            {
                exp = passExp;

                if (exp)
                    StartCoroutine(Expand(passCD));
                else
                    StartCoroutine(Collapse(passCD));
            }
        }

        public void Select(bool passSelect)
        {
            Toggle(passSelect, Settings.countDown);
            selected = passSelect;
        }

        public virtual Vector Clone()
        {
            return this;
        }

        // ANIMATION Functions
        protected virtual IEnumerator Expand(int passCD)
        {
            //overwritten;
            //yield return new WaitForFixedUpdate();
            yield return null;
        }

        protected virtual IEnumerator Collapse(int passCD)
        {
            //overwritten;
            //  yield return new WaitForFixedUpdate();
            yield return null;
        }
    }
}