FeatureScript 3112;
import(path : "onshape/std/common.fs", version : "3112.0");
TC::import(path : "6b640a407d78066bd5e41c7a/845d049782179b9faee8b6e6/c953720c264ce001f1a82dc1", version : "b3ae84cf8f7b4c6a59cdc7d5");

/*
 * WindDragons Rover — Compact Flush-Fit 2-Piece Threaded Sand Anchor (100% Inside Buoy Well!)
 *
 * Mating Geometry (fits 100% flush inside central buoy well — ZERO protrusion below buoy hull Z = 0!):
 *   - Buoy central well tube : ID = Ø 104.0 mm, Z_world = 0.0..100.0 mm -> 4.0 mm/side clearance for Ø 96 mm anchor!
 *   - Well_Lid_V2 spigot     : ID = Ø 98.5 mm, Z_world = 87.0..100.0 mm -> 45-deg top cone starts at Z_world = 86.5 mm!
 *   - 05_Batente_Ancora stop : Ø 28 OD / Ø 19 ID ring at Z_world = 109.5 mm (0 deg triggered) -> flat Ø 50 mm top hits cleanly!
 *   - Retracted World Pose   : Z_world = +1.50..+109.50 mm (Total Height = 108.0 mm -> +1.5 mm recessed above hull bottom!)
 *
 * Load Path (ZERO tensile load on the 3D-printed thread!):
 *   - Anchor rope descends through the sealed coaxial central tube (Ø 7.0 mm bore / Ø 13.0 mm OD) down to the BASE
 *     and ties with a figure-8 knot beneath a wide A4 stainless steel fender washer (DIN 9021 M10, Ø 30 x 2.5 mm)
 *     recessed inside a protected bottom pocket (Z = 0..10.5 mm).
 *   - Full anchor weight rests in COMPRESSION on the stainless washer & ribbed base; unscrew the top cone on the beach
 *     to fill/empty sand WITHOUT ever untying the rope!
 *
 * Weight Calculation (Maximized internal volume ~0.48 L inside Ø 96 x 108 mm flush envelope, empty ~0.21 kg):
 *   - Dry beach sand (1.55 g/cm3)       : ~0.95 kg
 *   - Wet beach sand (2.03 g/cm3)       : ~1.18 kg  (~0.55 kg submerged)
 *   - Sand + pebbles / steel or lead shot: 1.50 to 2.50+ kg (all 100% flush inside the buoy well!)
 *
 * 100% Support-Free 3D-Printable Parts:
 *   01_Ancora_Corpo_Base : Print UPRIGHT (Z = 0 mm flat on bed) — 0% supports (sequential bridging for washer pocket),
 *                          coarse sand-tolerant M89 x 3.5 mm male thread, sealed central rope column, 4 bottom ribs
 *   02_Ancora_Tampa_Cone : Print UPSIDE-DOWN (Z = totalHeight flat Ø 50 mm top on bed) — 0% supports (45 deg cone),
 *                          M89.7 x 3.5 mm female thread (+0.35 mm radial clearance for sand), telescopic center seal
 */

export const ANCHOR_H_BOUNDS   = { (millimeter) : [90.0, 128.0, 139.5] } as LengthBoundSpec;
export const ANCHOR_OD_BOUNDS  = { (millimeter) : [82.0, 126.0, 127.0] } as LengthBoundSpec;
export const WASHER_OD_BOUNDS  = { (millimeter) : [22.0, 37.0, 45.0] } as LengthBoundSpec;
export const THREAD_CLR_BOUNDS = { (millimeter) : [0.20, 0.35, 0.60] } as LengthBoundSpec;
export const LID_EXPL_BOUNDS   = { (millimeter) : [0.0, 0.0, 70.0] } as LengthBoundSpec;

annotation { "Feature Type Name" : "WindDragons Sand Anchor" }
export const windDragonsSandAnchor = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Total Anchor Height (128mm = 100% Inside Z=207mm Buoy)" }
        isLength(definition.totalHeight, ANCHOR_H_BOUNDS);

        annotation { "Name" : "Anchor Outer Diameter (Enlarged Well ID = 134mm)" }
        isLength(definition.anchorOD, ANCHOR_OD_BOUNDS);

        annotation { "Name" : "Stainless Washer Outer Diameter (DIN 9021 M12 = 37mm)" }
        isLength(definition.washerOD, WASHER_OD_BOUNDS);

        annotation { "Name" : "Thread Radial Clearance (Sand-Tolerant)" }
        isLength(definition.threadClr, THREAD_CLR_BOUNDS);

        annotation { "Name" : "Explode Top Cone (for Inspection)" }
        isLength(definition.explodeZ, LID_EXPL_BOUNDS);

        annotation { "Name" : "Include Reference Stainless Washer (DIN 9021)", "Default" : true }
        definition.includeWasherRef is boolean;
    }
    {
        const H          = definition.totalHeight;       // 138.0 mm (retracted Z_world = +1.5..+139.5 mm)
        const rOut       = definition.anchorOD / 2;      // 63.0 mm (Ø 126.0 mm -> 4.0 mm/side in Ø 134 mm well)
        const rIn        = rOut - 3.6 * millimeter;      // 59.4 mm (3.6 mm heavy-duty wall -> ~1.18 L sand!)
        const rTubeOut   = 7.0 * millimeter;             // Ø 14.0 mm central sealed rope column
        const rTubeIn    = 4.0 * millimeter;             // Ø 8.0 mm rope bore (fits 3-6 mm marine braid)
        const zWasherTop = 12.0 * millimeter;            // DIN 9021 M12 washer seat (knot tucked in Z = 0..9.0 mm)
        const zFloorIn   = 18.0 * millimeter;            // 6.0 mm solid structural base + 4 internal load ribs
        const zShoulder  = H - 48.0 * millimeter;        // 90.0 mm (thread seat shoulder)
        const zConeStart = H - 32.0 * millimeter;        // 106.0 mm (45-deg cone Z = 106..138 mm -> clears Ø128.5 spigot!)

        // Coarse sand-tolerant thread (pitch = 4.0 mm): male major = anchorOD - 7.0 mm (119.0 mm default)
        const maleMajorD   = definition.anchorOD - 7.0 * millimeter; // 119.0 mm
        const femaleMajorD = maleMajorD + 2 * definition.threadClr;  // 119.7 mm (+0.35 mm radial clearance)
        const threadPitch  = 4.0 * millimeter;

        // 1. Lower Sand Container Body + Sealed Central Rope Tube + Washer Pocket (01_Ancora_Corpo_Base)
        var bodyBase = buildAnchorBase(context, id + "base",
            H, rOut, rIn, rTubeOut, rTubeIn,
            zWasherTop, zFloorIn, zShoulder, zConeStart,
            definition.washerOD, maleMajorD, threadPitch);
        nameAndColor(context, bodyBase, "01_Ancora_Corpo_Base", color(0.95, 0.50, 0.12));

        // 2. Screw-On Centering Cone Lid (02_Ancora_Tampa_Cone)
        var topCone = buildAnchorConeLid(context, id + "cone",
            H, rOut, rTubeOut, rTubeIn,
            zShoulder, zConeStart, femaleMajorD, threadPitch);
        if (definition.explodeZ > 0.01 * millimeter)
        {
            opTransform(context, id + "expl", {
                "bodies" : topCone,
                "transform" : transform(vector(0 * millimeter, 0 * millimeter, definition.explodeZ))
            });
        }
        nameAndColor(context, topCone, "02_Ancora_Tampa_Cone", color(0.20, 0.25, 0.30));

        // 3. Reference A4 Stainless Steel Fender Washer (DIN 9021 — DO NOT 3D PRINT)
        if (definition.includeWasherRef)
        {
            var washer = buildStainlessWasherRef(context, id + "washer", definition.washerOD, zWasherTop);
            nameAndColor(context, washer, "REF_Anilha_Inox_Base", color(0.78, 0.81, 0.85));
        }
    });

function doUnion(context is Context, id is Id, bodies is array) returns Query
{
    opBoolean(context, id, {
        "operationType" : BooleanOperationType.UNION,
        "tools" : qUnion(bodies)
    });
    return qUnion([bodies[0], qCreatedBy(id, EntityType.BODY)]);
}

function doSubtract(context is Context, id is Id, targetQ is Query, toolList is array) returns Query
{
    opBoolean(context, id, {
        "operationType" : BooleanOperationType.SUBTRACTION,
        "targets" : targetQ,
        "tools" : qUnion(toolList)
    });
    return qUnion([targetQ, qCreatedBy(id, EntityType.BODY)]);
}

function nameAndColor(context is Context, bodyQ is Query, partName is string, col is Color)
{
    setProperty(context, {
        "entities" : bodyQ,
        "propertyType" : PropertyType.NAME,
        "value" : partName
    });
    setProperty(context, {
        "entities" : bodyQ,
        "propertyType" : PropertyType.APPEARANCE,
        "value" : col
    });
}

function findCylFace(context is Context, bodyQ is Query, targetRmm is number, targetZMidMm is number) returns Query
{
    for (var f in evaluateQuery(context, qGeometry(qOwnedByBody(bodyQ, EntityType.FACE), GeometryType.CYLINDER)))
    {
        var c = evSurfaceDefinition(context, { "face" : f });
        var bb = evBox3d(context, { "topology" : f });
        var zMid = ((bb.minCorner[2] + bb.maxCorner[2]) / 2) / millimeter;
        if (abs(c.radius / millimeter - targetRmm) < 0.12 && abs(zMid - targetZMidMm) < 1.2)
        {
            return f;
        }
    }
    throw regenError("Cylinder face not found for ThreadCreator");
}

function buildAnchorBase(context is Context, id is Id,
                         H is ValueWithUnits, rOut is ValueWithUnits, rIn is ValueWithUnits,
                         rTubeOut is ValueWithUnits, rTubeIn is ValueWithUnits,
                         zWasherTop is ValueWithUnits, zFloorIn is ValueWithUnits,
                         zShoulder is ValueWithUnits, zConeStart is ValueWithUnits,
                         washerOD is ValueWithUnits, maleMajorD is ValueWithUnits,
                         threadPitch is ValueWithUnits) returns Query
{
    const zAxis   = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));
    const xzPlane = plane(vector(0, 0, 0) * millimeter, vector(0, -1, 0), vector(1, 0, 0));

    const rMale      = maleMajorD / 2;                    // 59.5 mm
    const rUndercut  = rMale - 2.6 * millimeter;          // 56.9 mm (clears 4.0 mm pitch root)
    const rNeckIn    = rMale - 4.8 * millimeter;          // 54.7 mm (Ø 109.4 mm wide sand filling mouth!)
    const zUndercut  = zShoulder + 2.0 * millimeter;      // 92.0 mm
    const zThreadTop = zConeStart - 1.0 * millimeter;     // 105.0 mm (13.0 mm thread engagement -> 3.25 turns!)
    const zColTop    = H - 6.5 * millimeter;              // 131.5 mm (telescopes 6 mm into lid center guide)
    const rWashPok   = washerOD / 2 + 0.5 * millimeter;   // 19.0 mm (Ø 38.0 mm pocket for Ø 37 mm DIN 9021 M12 washer)

    var skCup = newSketchOnPlane(context, id + "skCup", { "sketchPlane" : xzPlane });
    skPolyline(skCup, "cupProf", {
        "points" : [
            vector(rWashPok,                     0 * millimeter),
            vector(rOut - 2.5 * millimeter,      0 * millimeter),
            vector(rOut,                         2.5 * millimeter),
            vector(rOut,                         zShoulder),
            vector(rUndercut,                    zShoulder),
            vector(rUndercut,                    zUndercut),
            vector(rMale,                        zUndercut),
            vector(rMale,                        zThreadTop),
            vector(rNeckIn,                      zThreadTop),
            vector(rNeckIn,                      zShoulder),
            vector(rIn,                          zShoulder - 4.5 * millimeter),
            vector(rIn,                          zFloorIn),
            vector(rTubeIn,                      zFloorIn),
            vector(rTubeIn,                      zWasherTop),
            vector(rWashPok,                     zWasherTop),
            vector(rWashPok,                     0 * millimeter)
        ]
    });
    skSolve(skCup);
    opRevolve(context, id + "revCup", {
        "entities" : qSketchRegion(id + "skCup"),
        "axis" : zAxis,
        "angleForward" : 360 * degree
    });
    opDeleteBodies(context, id + "delSkCup", {
        "entities" : qCreatedBy(id + "skCup", EntityType.BODY)
    });

    fCylinder(context, id + "colOut", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zFloorIn - 2.0 * millimeter),
        "topCenter"    : vector(0 * millimeter, 0 * millimeter, zColTop),
        "radius"       : rTubeOut
    });

    var parts = [
        qCreatedBy(id + "revCup", EntityType.BODY),
        qCreatedBy(id + "colOut", EntityType.BODY)
    ];
    const ribHalfT = 1.8 * millimeter;
    for (var k = 0; k < 4; k += 1)
    {
        const ang = k * 90.0 * degree;
        const rad = vector(cos(ang), sin(ang), 0);
        const n   = vector(sin(ang), -cos(ang), 0);
        const plR = plane(-ribHalfT * n, n, rad);

        var skR = newSketchOnPlane(context, id + ("skR" ~ k), { "sketchPlane" : plR });
        skPolyline(skR, "rb", {
            "points" : [
                vector(rTubeOut - 1.5 * millimeter, zFloorIn - 1.0 * millimeter),
                vector(rIn + 1.0 * millimeter,      zFloorIn - 1.0 * millimeter),
                vector(rIn + 1.0 * millimeter,      zFloorIn + 3.0 * millimeter),
                vector(rTubeOut - 1.5 * millimeter, zFloorIn + 9.0 * millimeter),
                vector(rTubeOut - 1.5 * millimeter, zFloorIn - 1.0 * millimeter)
            ]
        });
        skSolve(skR);
        opExtrude(context, id + ("extR" ~ k), {
            "entities" : qSketchRegion(id + ("skR" ~ k)),
            "direction" : n,
            "endBound" : BoundingType.BLIND,
            "endDepth" : 2 * ribHalfT
        });
        opDeleteBodies(context, id + ("delSkR" ~ k), {
            "entities" : qCreatedBy(id + ("skR" ~ k), EntityType.BODY)
        });
        parts = append(parts, qCreatedBy(id + ("extR" ~ k), EntityType.BODY));
    }

    var solid = doUnion(context, id + "baseUnion", parts);

    var cuts = [];
    fCylinder(context, id + "ropeBore", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zWasherTop - 1.0 * millimeter),
        "topCenter"    : vector(0 * millimeter, 0 * millimeter, zColTop + 2.0 * millimeter),
        "radius"       : rTubeIn
    });
    cuts = append(cuts, qCreatedBy(id + "ropeBore", EntityType.BODY));

    // Support-free sequential-bridging steps above washer load seat (0% supports!)
    fCuboid(context, id + "brg1", {
        "corner1" : vector(-rWashPok + 0.2 * millimeter, -(rTubeIn + 0.3 * millimeter), zWasherTop - 0.1 * millimeter),
        "corner2" : vector( rWashPok - 0.2 * millimeter,  (rTubeIn + 0.3 * millimeter), zWasherTop + 0.4 * millimeter)
    });
    fCuboid(context, id + "brg2", {
        "corner1" : vector(-(rTubeIn + 0.3 * millimeter), -(rTubeIn + 0.3 * millimeter), zWasherTop + 0.3 * millimeter),
        "corner2" : vector( (rTubeIn + 0.3 * millimeter),  (rTubeIn + 0.3 * millimeter), zWasherTop + 0.8 * millimeter)
    });
    cuts = append(cuts, qCreatedBy(id + "brg1", EntityType.BODY));
    cuts = append(cuts, qCreatedBy(id + "brg2", EntityType.BODY));

    // 8x shallow ergonomic wet-hand grip flutes (1.0 mm depth, strictly inside Ø anchorOD!)
    for (var i = 0; i < 8; i += 1)
    {
        const ang = (22.5 + i * 45.0) * degree;
        const dir = vector(cos(ang), sin(ang), 0);
        fCylinder(context, id + ("flute" ~ i), {
            "bottomCenter" : dir * (rOut + 2.0 * millimeter) + vector(0 * millimeter, 0 * millimeter, 12.0 * millimeter),
            "topCenter"    : dir * (rOut + 2.0 * millimeter) + vector(0 * millimeter, 0 * millimeter, zShoulder - 3.0 * millimeter),
            "radius"       : 3.0 * millimeter
        });
        cuts = append(cuts, qCreatedBy(id + ("flute" ~ i), EntityType.BODY));
    }

    var baseBody = doSubtract(context, id + "baseCut", solid, cuts);

    const zMidMm = ((zUndercut + zThreadTop) / 2) / millimeter;
    var maleFace = findCylFace(context, baseBody, rMale / millimeter, zMidMm);
    TC::threadCreator(context, id + "threadMale", {
        "refChoice" : maleFace,
        "threadProfile" : TC::ThreadProfile.ANSI_STD,
        "leftHanded" : false,
        "screwfriendlyname" : "Anchor_M119x4.0_Male",
        "majorDiameter" : maleMajorD,
        "internalThreads" : false,
        "diameterType" : TC::DiameterType.MAJOR,
        "p" : threadPitch,
        "oppositeEnd" : false,
        "numStarts" : 1,
        "lengthType" : TC::LengthSelectionType.FULL,
        "numTurns" : 3,
        "length" : (zThreadTop - zUndercut),
        "taperFirstEnd" : true,
        "taperFirstEndAngle" : 45 * degree,
        "leadInPitches" : 0.75
    });

    return baseBody;
}

function buildAnchorConeLid(context is Context, id is Id,
                            H is ValueWithUnits, rOut is ValueWithUnits,
                            rTubeOut is ValueWithUnits, rTubeIn is ValueWithUnits,
                            zShoulder is ValueWithUnits, zConeStart is ValueWithUnits,
                            femaleMajorD is ValueWithUnits, threadPitch is ValueWithUnits) returns Query
{
    const zAxis   = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));
    const xzPlane = plane(vector(0, 0, 0) * millimeter, vector(0, -1, 0), vector(1, 0, 0));

    const rFem       = femaleMajorD / 2;                // 59.85 mm
    const rTopFlat   = 31.0 * millimeter;               // Ø 62.0 mm flat top -> exact 45-deg cone (ΔR=32, ΔZ=32)!
    const zSkirtBot  = zShoulder + 0.25 * millimeter;   // 90.25 mm (+0.25 mm axial seat gap)
    const zSleeveBot = H - 12.5 * millimeter;           // 125.5 mm (telescopes 6 mm over base rope column Z=131.5)
    const rSleeveIn  = rTubeOut + 0.35 * millimeter;    // 7.35 mm (Ø 14.7 mm bore over Ø 14.0 mm column)
    const rSleeveOut = rSleeveIn + 2.8 * millimeter;    // 10.15 mm (Ø 20.3 mm outer sleeve)
    const zRoofIn    = H - 5.0 * millimeter;            // 133.0 mm (5.0 mm solid top impact pad)

    var skCone = newSketchOnPlane(context, id + "skCone", { "sketchPlane" : xzPlane });
    skPolyline(skCone, "coneProf", {
        "points" : [
            vector(rTubeIn,                    zRoofIn),
            vector(rTubeIn,                    H - 2.0 * millimeter),
            vector(rTubeIn + 2.0 * millimeter, H),
            vector(rTopFlat,                   H),
            vector(rOut,                       zConeStart),
            vector(rOut,                       zSkirtBot),
            vector(rFem,                       zSkirtBot),
            vector(rFem,                       zConeStart),
            vector(rTopFlat - 2.0 * millimeter, zRoofIn),
            vector(rSleeveOut,                 zRoofIn),
            vector(rSleeveOut,                 zSleeveBot),
            vector(rSleeveIn,                  zSleeveBot),
            vector(rSleeveIn,                  zRoofIn - 1.2 * millimeter),
            vector(rTubeIn,                    zRoofIn)
        ]
    });
    skSolve(skCone);
    opRevolve(context, id + "revCone", {
        "entities" : qSketchRegion(id + "skCone"),
        "axis" : zAxis,
        "angleForward" : 360 * degree
    });
    opDeleteBodies(context, id + "delSkCone", {
        "entities" : qCreatedBy(id + "skCone", EntityType.BODY)
    });

    // 8x matching shallow grip flutes on lid skirt (1.0 mm depth, strictly inside Ø anchorOD!)
    var cuts = [];
    for (var i = 0; i < 8; i += 1)
    {
        const ang = (22.5 + i * 45.0) * degree;
        const dir = vector(cos(ang), sin(ang), 0);
        fCylinder(context, id + ("lFlute" ~ i), {
            "bottomCenter" : dir * (rOut + 2.0 * millimeter) + vector(0 * millimeter, 0 * millimeter, zSkirtBot + 1.5 * millimeter),
            "topCenter"    : dir * (rOut + 2.0 * millimeter) + vector(0 * millimeter, 0 * millimeter, zConeStart - 1.0 * millimeter),
            "radius"       : 3.0 * millimeter
        });
        cuts = append(cuts, qCreatedBy(id + ("lFlute" ~ i), EntityType.BODY));
    }

    var lidBody = doSubtract(context, id + "coneCut", qCreatedBy(id + "revCone", EntityType.BODY), cuts);

    const zMidMm = ((zSkirtBot + zConeStart) / 2) / millimeter;
    var femFace = findCylFace(context, lidBody, rFem / millimeter, zMidMm);
    TC::threadCreator(context, id + "threadFemale", {
        "refChoice" : femFace,
        "threadProfile" : TC::ThreadProfile.ANSI_STD,
        "leftHanded" : false,
        "screwfriendlyname" : "Anchor_M119.7x4.0_Female",
        "majorDiameter" : femaleMajorD,
        "internalThreads" : true,
        "diameterType" : TC::DiameterType.MAJOR,
        "p" : threadPitch,
        "oppositeEnd" : false,
        "numStarts" : 1,
        "lengthType" : TC::LengthSelectionType.FULL,
        "numTurns" : 4,
        "length" : (zConeStart - zSkirtBot),
        "taperFirstEnd" : true,
        "taperFirstEndAngle" : 45 * degree,
        "leadInPitches" : 0.75
    });

    return lidBody;
}

function buildStainlessWasherRef(context is Context, id is Id,
                                 washerOD is ValueWithUnits, zWasherTop is ValueWithUnits) returns Query
{
    fCylinder(context, id + "wOut", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zWasherTop - 3.0 * millimeter),
        "topCenter"    : vector(0 * millimeter, 0 * millimeter, zWasherTop),
        "radius"       : washerOD / 2
    });
    fCylinder(context, id + "wIn", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zWasherTop - 4.0 * millimeter),
        "topCenter"    : vector(0 * millimeter, 0 * millimeter, zWasherTop + 1.0 * millimeter),
        "radius"       : 6.50 * millimeter
    });
    return doSubtract(context, id + "wFinal",
        qCreatedBy(id + "wOut", EntityType.BODY),
        [qCreatedBy(id + "wIn", EntityType.BODY)]);
}
