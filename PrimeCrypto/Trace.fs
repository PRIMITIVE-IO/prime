namespace PrimeCrypto

open System
open System.Numerics
open System.Text.Json

/// Structured trace engine mirroring Prime's Unity Breadcrumbs + DataVec bit packets.
module Trace =

    type Privacy =
        | Public
        | Private

    type FnMeta =
        { name: string
          privacy: string
          parameters: string list
          code: string }

    type NucleusVal =
        { name: string
          value: string
          bits: string }

    type ModuleMeta =
        { id: string
          label: string
          nucleus: NucleusVal list
          functions: FnMeta list }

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
          geoKind: string
          geoData: Map<string, obj> }

    type SceneTrace =
        { scene: string
          title: string
          language: string
          entryLabel: string
          modules: ModuleMeta list
          edges: (string * string * string * string) list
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

    type Tracer() =
        let mutable stepCounter = 0
        let mutable callStack : (string * string) list = [ ("MAIN", "main") ]
        let events = ResizeArray<TraceEvent>()

        member _.Depth = max 0 (callStack.Length - 1)

        member this.Enter(targetMod: string, targetFn: string, label: string, value: string, bits: string, geoKind: string, geoData: Map<string, obj>) =
            let (fromMod, fromFn) =
                match callStack with
                | head :: _ -> head
                | [] -> ("MAIN", "main")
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
                  geoKind = geoKind
                  geoData = geoData }
            )
            callStack <- (targetMod, targetFn) :: callStack

        member this.Exit(targetMod: string, targetFn: string, label: string, value: string, bits: string, geoKind: string, geoData: Map<string, obj>) =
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
                  geoKind = geoKind
                  geoData = geoData }
            )

        member this.Call<'a>(targetMod: string, targetFn: string, argLabel: string, argVal: string, argBits: string, geoKind: string, enterGeo: Map<string, obj>, body: unit -> 'a * string * string * Map<string, obj>) : 'a =
            this.Enter(targetMod, targetFn, argLabel, argVal, argBits, geoKind, enterGeo)
            let (res, resVal, resBits, exitGeo) = body ()
            this.Exit(targetMod, targetFn, targetFn + " -> " + resVal, resVal, resBits, geoKind, exitGeo)
            res

        member _.Events = events |> Seq.toList

    let serializeScene (scene: SceneTrace) : string =
        let opts = JsonSerializerOptions(WriteIndented = true)
        JsonSerializer.Serialize(scene, opts)
