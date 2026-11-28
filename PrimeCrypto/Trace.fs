namespace PrimeCrypto

open System
open System.Numerics
open System.Text.Json

/// Structured trace engine mirroring Prime's Unity Breadcrumbs, SmartClone coin stacks,
/// internal AST expression trees, and DataVec binary trit stacks.
module Trace =

    type AstNode =
        { id: string
          op: string        // "comp" | "add" | "sub" | "mult" | "mod" | "call" | "bitshift" | "modinv" | "ecdouble" | "ecadd" | "vecdot" | "xor" | "lit" | "var"
          label: string
          detail: string
          children: AstNode list }

    type FnMeta =
        { name: string
          privacy: string
          parameters: string list
          code: string
          ast: AstNode }

    type NucleusVal =
        { name: string
          value: string
          bits: string }

    type ModuleMeta =
        { id: string
          label: string
          nucleus: NucleusVal list
          functions: FnMeta list }

    type BitOpDetail =
        { op: string
          lhsLabel: string
          lhsVal: int
          lhsBits: string
          rhsLabel: string
          rhsVal: int
          rhsBits: string
          resLabel: string
          resVal: int
          resBits: string
          note: string }

    type TraceEvent =
        { step: int
          kind: string
          fromModule: string
          fromFn: string
          toModule: string
          toFn: string
          label: string
          value: string
          bits: string
          depth: int
          stackCounts: Map<string, int>
          bitOp: BitOpDetail option
          geoKind: string
          geoData: Map<string, obj> }

    type SceneTrace =
        { scene: string
          title: string
          language: string
          entryLabel: string
          modules: ModuleMeta list
          edges: string list list
          events: TraceEvent list
          summary: Map<string, obj> }

    let toBits (n: bigint) : string =
        let v = if n < 0I then -n else n
        if v = 0I then "0"
        else
            let rec loop acc x =
                if x = 0I then acc
                else
                    let bit = if (x % 2I) = 0I then "0" else "1"
                    loop (bit + acc) (x / 2I)
            let b = loop "" v
            if n < 0I then "-" + b else b

    let mkBitOp (op: string) (lhsL: string) (lhsV: int) (rhsL: string) (rhsV: int) (resL: string) (resV: int) (note: string) : BitOpDetail =
        { op = op
          lhsLabel = lhsL
          lhsVal = lhsV
          lhsBits = toBits (bigint (abs lhsV))
          rhsLabel = rhsL
          rhsVal = rhsV
          rhsBits = toBits (bigint (abs rhsV))
          resLabel = resL
          resVal = resV
          resBits = toBits (bigint (abs resV))
          note = note }

    let node id op label detail children =
        { id = id; op = op; label = label; detail = detail; children = children }

    type Tracer() =
        let mutable stepCounter = 0
        let mutable callStack : (string * string) list = [ ("MAIN", "main") ]
        let mutable activeCounts : Map<string, int> = Map.empty
        let events = ResizeArray<TraceEvent>()

        let incCount key =
            let cur = Map.tryFind key activeCounts |> Option.defaultValue 0
            activeCounts <- Map.add key (cur + 1) activeCounts

        let decCount key =
            let cur = Map.tryFind key activeCounts |> Option.defaultValue 0
            if cur <= 1 then activeCounts <- Map.remove key activeCounts
            else activeCounts <- Map.add key (cur - 1) activeCounts

        member _.Depth = max 0 (callStack.Length - 1)

        member this.Enter(targetMod: string, targetFn: string, label: string, value: string, bits: string, geoKind: string, geoData: Map<string, obj>, ?bitOp: BitOpDetail) =
            let (fromMod, fromFn) =
                match callStack with
                | head :: _ -> head
                | [] -> ("MAIN", "main")
            incCount (targetMod + "." + targetFn)
            stepCounter <- stepCounter + 1
            events.Add(
                { step = stepCounter
                  kind = "Enter"
                  fromModule = fromMod
                  fromFn = fromFn
                  toModule = targetMod
                  toFn = targetFn
                  label = label
                  value = value
                  bits = bits
                  depth = this.Depth + 1
                  stackCounts = activeCounts
                  bitOp = bitOp
                  geoKind = geoKind
                  geoData = geoData }
            )
            callStack <- (targetMod, targetFn) :: callStack

        member this.Exit(targetMod: string, targetFn: string, label: string, value: string, bits: string, geoKind: string, geoData: Map<string, obj>, ?bitOp: BitOpDetail) =
            let depthNow = this.Depth
            match callStack with
            | _ :: rest -> callStack <- rest
            | [] -> ()
            let (toMod, toFn) =
                match callStack with
                | head :: _ -> head
                | [] -> ("MAIN", "main")
            stepCounter <- stepCounter + 1
            events.Add(
                { step = stepCounter
                  kind = "Exit"
                  fromModule = targetMod
                  fromFn = targetFn
                  toModule = toMod
                  toFn = toFn
                  label = label
                  value = value
                  bits = bits
                  depth = depthNow
                  stackCounts = activeCounts
                  bitOp = bitOp
                  geoKind = geoKind
                  geoData = geoData }
            )
            decCount (targetMod + "." + targetFn)

        member this.Call<'a>(targetMod: string, targetFn: string, argLabel: string, argVal: string, argBits: string, geoKind: string, enterGeo: Map<string, obj>, body: unit -> 'a * string * string * Map<string, obj> * BitOpDetail option) : 'a =
            this.Enter(targetMod, targetFn, argLabel, argVal, argBits, geoKind, enterGeo)
            let (res, resVal, resBits, exitGeo, exitOp) = body ()
            match exitOp with
            | Some bo -> this.Exit(targetMod, targetFn, targetFn + " -> " + resVal, resVal, resBits, geoKind, exitGeo, bitOp = bo)
            | None -> this.Exit(targetMod, targetFn, targetFn + " -> " + resVal, resVal, resBits, geoKind, exitGeo)
            res

        member _.Events = events |> Seq.toList

    let serializeScene (scene: SceneTrace) : string =
        let opts = JsonSerializerOptions(WriteIndented = true)
        JsonSerializer.Serialize(scene, opts)
