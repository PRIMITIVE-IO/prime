using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public abstract class Controller : MonoBehaviour {
    protected Main SetMain;
    protected void Awake() {
        SetMain = GameObject.FindGameObjectWithTag("MAIN").GetComponent<Main>();
    }
}
