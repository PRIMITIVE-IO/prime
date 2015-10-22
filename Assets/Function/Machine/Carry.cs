using UnityEngine;
using System.Collections;

public class Carry : MonoBehaviour {

    int carryInd;
    GameObject Var1;
    DataCont data1;

    public void CarryBit(Trit trit1) {
        // CARRIES INSTANTANEOUSLY - Fix;

        // check bit above;
        Var1 = (GameObject)trit1.transform.parent.gameObject;
        data1 = (DataCont)Var1.transform.GetComponent<DataCont>();
        carryInd = data1.tritArr.IndexOf(trit1);

        trit1.StartCoroutine(trit1.Set(0, Settings.countDown)); // switch off 1st carried bit;
        trit1.SetData();

        if (carryInd == data1.tritArr.Count - 1) {
            // create bit and turn on;
            data1.AddTrit(0);
        }

        Trit nextTrit = data1.tritArr[carryInd + 1];

        if (nextTrit.state == 1) {
            // if bit above is on -> shut off bit 1 and carry to next;		
            CarryBit(nextTrit);
        }
        else {
            // set next bit to 1;
            nextTrit.StartCoroutine(nextTrit.Set(1, Settings.countDown));
            nextTrit.SetData();
        }
    }
}
