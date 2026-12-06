FeatureScript 3112;
import(path : "onshape/std/common.fs", version : "3112.0");
TC::import(path : "6b640a407d78066bd5e41c7a/845d049782179b9faee8b6e6/c953720c264ce001f1a82dc1", version : "b3ae84cf8f7b4c6a59cdc7d5");

/*
 * WindDragons Rover — Upper Quadrant Clamping Ring (Cinta) + Pin-Lock Waterproof Lid + Carbon GPS Mast
 *
 * Mating Geometry (matches "quadrantes boia" & "quadrantes boia V2" exact coordinates):
 *   - Buoy top collar inner wall : R = 110.0 mm (Ø 220.0 mm), Z = 162.0..187.0 mm
 *   - Buoy top collar outer wall : R = 113.0 mm (Ø 226.0 mm), Z = 165.0..187.0 mm (3.0 mm wall)
 *   - Buoy outer flat deck shelf : Z = 165.0 mm, R = 113.0..164.0 mm
 *   - Elevated IMU cap clearance : 04_Tampa_IMU top at Z = 181.5 mm (R <= 34 mm) -> +10.0 mm clear below lid!
 *   - base_gps carbon rod socket : Ø 12.0 mm center bore, 10.0 mm deep (Z_gps_base = Z_rod_top - 10.0 mm)
 *
 * 100% Support-Free & Bambu X1 Carbon (256 x 256 mm) Printable Parts:
 *   01_Cinta_Superior_Quadrantes : Print UPSIDE-DOWN (Z = 191.5 mm flat on bed) — 0% supports, Ø 240.4 mm
 *                                  Inverted U-channel wraps all 4 quadrants inside & out for permanent epoxy bonding
 *                                  (internal 45-deg V glue-lock grooves, zero radial holes -> 100% waterproof),
 *                                  top Ø224x3mm O-ring groove, and 4x helical bayonet hooks + detent
 *   02A_Tampa_Lock_Pinos         : Print UPSIDE-DOWN (Z = 246.5 mm flat on bed) — Ø 251.2 mm (small local tree supports
 *                                  only under the 4 integrated radial locking pins)
 *                                  Continuous 360-deg hole-free waterproof skirt, +30 mm extra cylindrical internal height,
 *                                  8 grip ribs, 4x integrated gusseted bayonet locking pins engaging under the cinta's
 *                                  helical hooks (28 deg twist-to-lock), central M30.5x2.5 internal threaded boss (Ø44 mm OD)
 *   02B_Torre_Mastro_Carbono     : Print UPSIDE-DOWN (Z = 278.5 mm flat on bed) — 0% supports, Ø 54.0 mm
 *                                  Screw-in M30x2.5 male threaded shank + 45-deg conical collar + 4 grip fins,
 *                                  35 mm total epoxy bonding depth for Ø12 mm carbon tube/rod (no M3 bolts!)
 *   03_Varao_Carbono_12mm        : Ø 12 x 10 mm carbon mast tube (L = 250 mm default, bonds 35 mm into lid+tower and
 *                                  10 mm into base_gps -> places GPS_Anemometer_3D base at Z = 483.5 mm)
 *   04_Vedante_Tampa_TPU         : Print FLAT on Z = 189.4 mm base in TPU 90A/95A — 0% supports, Ø 227.2 mm
 *                                  Flat-base trapezoidal D-seal (2.90 mm flat base -> 0.90 mm sealing crown, +0.65 mm
 *                                  compression above cinta top, 95% gland fill for smooth bayonet locking)
 */

export const CLAMP_CLR_BOUNDS = { (millimeter) : [0.05, 0.25, 0.60] } as LengthBoundSpec;
export const PIN_DIA_BOUNDS   = { (millimeter) : [3.0, 5.0, 6.0] } as LengthBoundSpec;
export const MAST_DIA_BOUNDS  = { (millimeter) : [8.0, 12.3, 18.0] } as LengthBoundSpec;
export const MAST_LEN_BOUNDS    = { (millimeter) : [100.0, 250.0, 500.0] } as LengthBoundSpec;
export const COLLAR_LIFT_BOUNDS = { (millimeter) : [0.0, 20.0, 50.0] } as LengthBoundSpec;
export const LID_EXTRA_H_BOUNDS = { (millimeter) : [0.0, 30.0, 80.0] } as LengthBoundSpec;
export const THREAD_CLR_BOUNDS  = { (millimeter) : [0.10, 0.25, 0.50] } as LengthBoundSpec;
export const LID_TWIST_BOUNDS   = { (degree) : [-2.0, 0.0, 32.0] } as AngleBoundSpec;

annotation { "Feature Type Name" : "WindDragons Top Clamp and Pin-Lock Lid" }
export const windDragonsTopClampLid = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Quadrant Collar Fit Clearance" }
        isLength(definition.fitClr, CLAMP_CLR_BOUNDS);

        annotation { "Name" : "Bayonet Lock Pin Diameter" }
        isLength(definition.pinDia, PIN_DIA_BOUNDS);

        annotation { "Name" : "Carbon Mast Socket Bore (for 12mm Rod)" }
        isLength(definition.mastDia, MAST_DIA_BOUNDS);

        annotation { "Name" : "Carbon Mast Length" }
        isLength(definition.mastLen, MAST_LEN_BOUNDS);

        annotation { "Name" : "Collar Vertical Lift (+20mm for Z=207mm Raised Well)" }
        isLength(definition.collarLift, COLLAR_LIFT_BOUNDS);

        annotation { "Name" : "Lid Extra Internal Height (+30mm Cylindrical Dome)" }
        isLength(definition.lidExtraH, LID_EXTRA_H_BOUNDS);

        annotation { "Name" : "Tower Thread Radial Clearance (M30x2.5)" }
        isLength(definition.towerThreadClr, THREAD_CLR_BOUNDS);

        annotation { "Name" : "Lid Twist Angle (0=Locked, 28=Open)" }
        isAngle(definition.lidTwist, LID_TWIST_BOUNDS);

        annotation { "Name" : "Include Carbon Mast Rod (03_Varao_Carbono_12mm)", "Default" : true }
        definition.includeMast is boolean;
    }
    {
        // Shared mating interface constants (shifted +collarLift = +20.0 mm for continuous-slope collar Z = 196.06/197.70..207.0 mm)
        const lift       = definition.collarLift;
        const extraH     = definition.lidExtraH;
        const zInLegBot  = 176.5 * millimeter + lift; // 196.5 mm (+0.44 mm clear of inner cone @ R=110, 10.75 mm vertical bond)
        const zOutLegIn  = 177.8 * millimeter + lift; // 197.8 mm (+0.26 mm epoxy gap above outer cone @ R=113.25)
        const zOutLegOut = 175.7 * millimeter + lift; // 195.7 mm (+0.25 mm epoxy gap above outer cone @ R=116.50, exact 32.7-deg bevel!)
        const zStopBot   = 175.5 * millimeter + lift; // 195.5 mm (+2.43 mm clear above outer cone @ R=120.20)
        const zCollarTop = 187.0 * millimeter + lift; // 207.0 mm
        const zCintaTop  = 191.5 * millimeter + lift; // 211.5 mm (TPU seal plane; +40.0 mm clear below lid ceiling 241.5 above 04_Tampa_IMU at 201.5!)
        const zLidBot    = 174.5 * millimeter + lift; // 194.5 mm (+1.68..4.89 mm clear above continuous 32.7-deg hull cone!)
        const zLidCeil   = zCintaTop + extraH;        // 241.5 mm (+30.0 mm extra internal cylindrical headroom)
        const zLidTop    = 196.5 * millimeter + lift + extraH; // 246.5 mm (preserves exact 5.0 mm solid roof)
        const zTowerTop  = 228.5 * millimeter + lift + extraH; // 278.5 mm (preserves exact 32.0 mm tower height)
        const zRodBot    = 193.5 * millimeter + lift + extraH; // 243.5 mm (250 mm rod top = 493.5 mm -> GPS base at 483.5 mm!)

        const rCollarIn   = 110.0 * millimeter;
        const rCollarOut  = 113.0 * millimeter;
        const rInWallIn   = 107.25 * millimeter;
        const rInWallOut  = rCollarIn - definition.fitClr;  // 109.75 mm
        const rOutWallIn  = rCollarOut + definition.fitClr; // 113.25 mm
        const rOutWallOut = 116.50 * millimeter;
        const rHookOut    = 120.20 * millimeter;            // Ø 240.4 mm max over bayonet hooks
        const rLidIn      = 120.60 * millimeter;            // +0.40 mm radial clearance over hooks
        const rLidOut     = 124.60 * millimeter;            // Ø 249.2 mm skirt (Ø 251.2 mm over grip ribs -> fits X1C!)

        const zPinLocked  = 178.5 * millimeter + lift; // 198.5 mm (raised +3.0 mm to clear continuous 32.7-deg cone)
        const rPin        = definition.pinDia / 2;
        const zHookFlat   = zPinLocked + rPin + 0.20 * millimeter; // 201.2 mm (10.3 mm solid hook below 211.5 mm top)
        const zHookEntry  = zHookFlat + 2.00 * millimeter;         // 203.2 mm (2.0 mm helical clamp stroke)

        const towerMaleD = 30.0 * millimeter;
        const towerFemD  = towerMaleD + 2 * definition.towerThreadClr; // 30.50 mm default (+0.25 mm radial clearance)
        const towerPitch = 2.5 * millimeter;

        // Kinematic transform for lid assembly (twist + slight lift as pins ride out of helical ramp)
        const zAxis = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));
        var lidLift = 0.0 * millimeter;
        if (definition.lidTwist > 12.0 * degree)
        {
            const frac = min(1.0, (definition.lidTwist - 12.0 * degree) / (16.0 * degree));
            lidLift = frac * 2.0 * millimeter;
        }
        const lidXform = transform(vector(0 * millimeter, 0 * millimeter, lidLift)) * rotationAround(zAxis, definition.lidTwist);

        // 1. Upper Quadrant Clamping Ring (01_Cinta_Superior_Quadrantes)
        var cinta = buildClampingCinta(context, id + "cinta",
            zInLegBot, zOutLegIn, zOutLegOut, zStopBot, zCollarTop, zCintaTop,
            rInWallIn, rInWallOut, rOutWallIn, rOutWallOut, rHookOut,
            zHookFlat, zHookEntry, definition.fitClr);
        nameAndColor(context, cinta, "01_Cinta_Superior_Quadrantes", color(0.18, 0.22, 0.27));

        // 2A. Pin-Lock Waterproof Top Lid (02A_Tampa_Lock_Pinos)
        var lid = buildPinLockLid(context, id + "lid",
            zLidBot, zCintaTop, zLidCeil, zLidTop,
            rLidIn, rLidOut, zPinLocked, definition.pinDia, towerFemD, towerPitch);
        if (abs(definition.lidTwist) > 0.001 * degree || lidLift > 0.001 * millimeter)
        {
            opTransform(context, id + "moveLid", { "bodies" : lid, "transform" : lidXform });
        }
        nameAndColor(context, lid, "02A_Tampa_Lock_Pinos", color(0.92, 0.94, 0.96));

        // 2B. Screw-In Carbon Mast Bonding Tower (02B_Torre_Mastro_Carbono)
        var tower = buildMastTower(context, id + "tower",
            zLidTop, zTowerTop, zRodBot, definition.mastDia, towerMaleD, towerPitch);
        if (abs(definition.lidTwist) > 0.001 * degree || lidLift > 0.001 * millimeter)
        {
            opTransform(context, id + "moveTower", { "bodies" : tower, "transform" : lidXform });
        }
        nameAndColor(context, tower, "02B_Torre_Mastro_Carbono", color(0.95, 0.48, 0.12));

        // 3. Carbon Mast Tube / Rod (03_Varao_Carbono_12mm)
        if (definition.includeMast)
        {
            var mast = buildCarbonMast(context, id + "mast", zRodBot, definition.mastLen);
            if (abs(definition.lidTwist) > 0.001 * degree || lidLift > 0.001 * millimeter)
            {
                opTransform(context, id + "moveMast", { "bodies" : mast, "transform" : lidXform });
            }
            nameAndColor(context, mast, "03_Varao_Carbono_12mm", color(0.11, 0.11, 0.13));
        }

        // 4. Flat-Base Printable TPU Sealing Ring (04_Vedante_Tampa_TPU — print flat in TPU 90A/95A, 0% supports!)
        var tpuSeal = buildTpuLidSeal(context, id + "tpuSeal", zCintaTop);
        nameAndColor(context, tpuSeal, "04_Vedante_Tampa_TPU", color(0.85, 0.22, 0.14));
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

/*
 * Part 01: 01_Cinta_Superior_Quadrantes (Print UPSIDE-DOWN with Z = 191.5 mm flat on bed — 0% supports!)
 * Inverted U-channel clamping collar that wraps all 4 buoy quadrants both inside (R=107.25..109.75)
 * and outside (R=113.25..116.50), seats on the flat deck shelf Z=165.0 mm, carries a continuous 360-deg
 * top O-ring groove (Ø224.3 x 3.0 mm silicone cord), 4x M3 quadrant clamp bolt holes (45/135/225/315 deg),
 * and 4x outer helical bayonet hooks with tactile locking detents & end stops.
 */
function buildClampingCinta(context is Context, id is Id,
                            zInLegBot is ValueWithUnits, zOutLegIn is ValueWithUnits,
                            zOutLegOut is ValueWithUnits, zStopBot is ValueWithUnits,
                            zCollarTop is ValueWithUnits, zCintaTop is ValueWithUnits,
                            rInWallIn is ValueWithUnits, rInWallOut is ValueWithUnits,
                            rOutWallIn is ValueWithUnits, rOutWallOut is ValueWithUnits,
                            rHookOut is ValueWithUnits,
                            zHookFlat is ValueWithUnits, zHookEntry is ValueWithUnits,
                            fitClr is ValueWithUnits) returns Query
{
    const zAxis = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));
    const xzPlane = plane(vector(0, 0, 0) * millimeter, vector(0, -1, 0), vector(1, 0, 0));

    // 1. Main 360-deg inverted-U clamping collar with top O-ring groove, 32.7-deg beveled outer seat & internal glue-lock V-grooves
    const zSlotTop  = zCollarTop + fitClr; // 207.25 mm
    const zOringBot = zCintaTop - 2.10 * millimeter; // 209.40 mm (compresses Ø3.0 mm O-ring by 0.9 mm = 30%)
    const rOringIn  = 110.50 * millimeter;
    const rOringOut = 113.80 * millimeter; // 3.30 mm wide gland
    const zGlueMid  = 0.5 * (zOutLegIn + zSlotTop); // 202.525 mm (45-deg V-grooves on both inner U-channel faces for epoxy lock)

    var skRing = newSketchOnPlane(context, id + "skRing", { "sketchPlane" : xzPlane });
    skPolyline(skRing, "uProfile", {
        "points" : [
            vector(rOutWallOut, zOutLegOut),
            vector(rOutWallOut, zCintaTop),
            vector(rOringOut,   zCintaTop),
            vector(rOringOut,   zOringBot),
            vector(rOringIn,    zOringBot),
            vector(rOringIn,    zCintaTop),
            vector(rInWallIn,   zCintaTop),
            vector(rInWallIn,   zInLegBot),
            vector(rInWallOut - 1.0 * millimeter, zInLegBot),
            vector(rInWallOut,  zInLegBot + 1.2 * millimeter),
            vector(rInWallOut,  zGlueMid - 0.7 * millimeter),
            vector(rInWallOut - 0.5 * millimeter, zGlueMid),
            vector(rInWallOut,  zGlueMid + 0.7 * millimeter),
            vector(rInWallOut,  zSlotTop),
            vector(rOutWallIn,  zSlotTop),
            vector(rOutWallIn,  zGlueMid + 0.7 * millimeter),
            vector(rOutWallIn + 0.5 * millimeter, zGlueMid),
            vector(rOutWallIn,  zGlueMid - 0.7 * millimeter),
            vector(rOutWallIn,  zOutLegIn),
            vector(rOutWallOut, zOutLegOut)
        ]
    });
    skSolve(skRing);
    opRevolve(context, id + "revRing", {
        "entities" : qSketchRegion(id + "skRing"),
        "axis" : zAxis,
        "angleForward" : 360 * degree
    });
    opDeleteBodies(context, id + "delSkRing", {
        "entities" : qCreatedBy(id + "skRing", EntityType.BODY)
    });

    // 2. Build 1 helical bayonet hook + tactile detent + physical end stop at theta_base = 45 deg,
    //    then circular-pattern 4x around Z (at 45, 135, 225, 315 deg — centered on each quadrant!).
    //    Entry gap: 45 deg (+/- 4 deg open -> 16.5 mm arc clearance for Ø5 mm pin)
    //    Hook body: 41 deg clockwise to 13 deg (28 deg arc); ramp over 41..27 deg; detent at 21.0 deg;
    //    Locked pin center: 16.5 deg; solid vertical end stop: 13..9 deg.
    const rHookIn = rOutWallOut - 0.8 * millimeter; // 115.7 mm (0.8 mm overlap into outer wall)

    // Plane at theta = 41 deg with normal pointing clockwise (-theta direction) so angleForward sweeps 41 -> 13 deg!
    const aStart = 41.0 * degree;
    const rad41  = vector(cos(aStart), sin(aStart), 0);
    const cw41   = vector(sin(aStart), -cos(aStart), 0); // clockwise tangent at 41 deg
    const pl41   = plane(vector(0, 0, 0) * millimeter, cw41, rad41);

    var skHook = newSketchOnPlane(context, id + "skHook", { "sketchPlane" : pl41 });
    skPolyline(skHook, "hRect", {
        "points" : [
            vector(rHookIn,  zHookFlat),
            vector(rHookOut, zHookFlat),
            vector(rHookOut, zCintaTop),
            vector(rHookIn,  zCintaTop),
            vector(rHookIn,  zHookFlat)
        ]
    });
    skSolve(skHook);
    opRevolve(context, id + "revHook", {
        "entities" : qSketchRegion(id + "skHook"),
        "axis" : line(vector(0, 0, 0) * millimeter, vector(0, 0, -1)), // -Z axis sweeps clockwise from 41 -> 13 deg
        "angleForward" : 28.0 * degree
    });
    opDeleteBodies(context, id + "delSkHook", {
        "entities" : qCreatedBy(id + "skHook", EntityType.BODY)
    });

    // Vertical physical end-stop block (13 deg -> 9 deg, Z = zStopBot..zCintaTop)
    const aStop = 13.0 * degree;
    const rad13 = vector(cos(aStop), sin(aStop), 0);
    const cw13  = vector(sin(aStop), -cos(aStop), 0);
    const pl13  = plane(vector(0, 0, 0) * millimeter, cw13, rad13);

    var skStop = newSketchOnPlane(context, id + "skStop", { "sketchPlane" : pl13 });
    skPolyline(skStop, "sRect", {
        "points" : [
            vector(rHookIn,  zStopBot),
            vector(rHookOut, zStopBot),
            vector(rHookOut, zCintaTop),
            vector(rHookIn,  zCintaTop),
            vector(rHookIn,  zStopBot)
        ]
    });
    skSolve(skStop);
    opRevolve(context, id + "revStop", {
        "entities" : qSketchRegion(id + "skStop"),
        "axis" : line(vector(0, 0, 0) * millimeter, vector(0, 0, -1)),
        "angleForward" : 4.0 * degree
    });
    opDeleteBodies(context, id + "delSkStop", {
        "entities" : qCreatedBy(id + "skStop", EntityType.BODY)
    });

    // Smooth entry tightening ramp cut (41 deg -> 27 deg: lifts bottom edge from zHookFlat=178.2 up to zHookEntry=180.2)
    // Drawn on tangential plane at theta = 34 deg with normal = -rad34, x = cw34 -> (-rad34) x cw34 = +Z!
    const aRamp = 34.0 * degree;
    const rad34 = vector(cos(aRamp), sin(aRamp), 0);
    const cw34  = vector(sin(aRamp), -cos(aRamp), 0); // +u goes clockwise (41 -> 27 deg), +v goes +Z
    const plRamp = plane(rad34 * (rOutWallOut + 0.08 * millimeter), -rad34, cw34);
    const halfArc = 14.8 * millimeter; // ~7 deg at R=120 mm

    var skRamp = newSketchOnPlane(context, id + "skRamp", { "sketchPlane" : plRamp });
    skPolyline(skRamp, "rampTri", {
        "points" : [
            vector(-halfArc - 2.0 * millimeter, zHookEntry + 0.3 * millimeter),
            vector( halfArc,                    zHookFlat),
            vector( halfArc,                    zHookFlat - 4.0 * millimeter),
            vector(-halfArc - 2.0 * millimeter, zHookFlat - 4.0 * millimeter),
            vector(-halfArc - 2.0 * millimeter, zHookEntry + 0.3 * millimeter)
        ]
    });
    skSolve(skRamp);
    opExtrude(context, id + "extRamp", {
        "entities" : qSketchRegion(id + "skRamp"),
        "direction" : rad34,
        "endBound" : BoundingType.BLIND,
        "endDepth" : 6.0 * millimeter
    });
    opDeleteBodies(context, id + "delSkRamp", {
        "entities" : qCreatedBy(id + "skRamp", EntityType.BODY)
    });

    var hookRamped = doSubtract(context, id + "cutRamp",
        qCreatedBy(id + "revHook", EntityType.BODY),
        [qCreatedBy(id + "extRamp", EntityType.BODY)]);

    // Rounded tactile detent bump at theta = 21.0 deg (0.8 mm bump growing toward -Z = UP when printed upside-down!)
    const aDet = 21.0 * degree;
    const radDet = vector(cos(aDet), sin(aDet), 0);
    fCylinder(context, id + "detent", {
        "bottomCenter" : radDet * (rOutWallOut - 0.3 * millimeter) + vector(0 * millimeter, 0 * millimeter, zHookFlat),
        "topCenter"    : radDet * (rHookOut - 0.1 * millimeter)    + vector(0 * millimeter, 0 * millimeter, zHookFlat),
        "radius"       : 0.85 * millimeter
    });

    var hookUnit = doUnion(context, id + "hookUnit", [
        hookRamped,
        qCreatedBy(id + "revStop", EntityType.BODY),
        qCreatedBy(id + "detent", EntityType.BODY)
    ]);

    // Pattern the single hook unit 4x around Z (at 0, 90, 180, 270 deg offsets)
    var xforms = [];
    var names  = [];
    for (var k = 1; k < 4; k += 1)
    {
        xforms = append(xforms, rotationAround(zAxis, k * 90 * degree));
        names  = append(names, "hk" ~ k);
    }
    opPattern(context, id + "patHooks", {
        "entities" : hookUnit,
        "transforms" : xforms,
        "instanceNames" : names
    });

    return doUnion(context, id + "cintaUnion", [
        qCreatedBy(id + "revRing", EntityType.BODY),
        hookUnit,
        qCreatedBy(id + "patHooks", EntityType.BODY)
    ]);
}

/*
 * Part 02A: 02A_Tampa_Lock_Pinos (Print UPSIDE-DOWN with Z = 246.5 mm flat on bed; small local supports only under 4 pins)
 * Waterproof continuous 360-deg hole-free skirt lid with +30 mm extra cylindrical internal height (ceiling Z = 241.5 mm,
 * +40.0 mm clear above 04_Tampa_IMU), 45-deg self-supporting internal TPU sealing ledge (R = 108.0..119.8 mm @ Z = 211.5 mm),
 * 8 external grip ribs, 4x integrated radial bayonet locking pins with lower reinforcement gussets (at 16.5/106.5/196.5/286.5 deg),
 * and a central through-threaded M30.5x2.5 female boss (Ø 44.0 mm OD, Z = 231.5..246.5 mm, +30.0 mm clear above IMU) for 02B_Torre_Mastro_Carbono.
 */
function buildPinLockLid(context is Context, id is Id,
                         zLidBot is ValueWithUnits, zCintaTop is ValueWithUnits,
                         zLidCeil is ValueWithUnits, zLidTop is ValueWithUnits,
                         rLidIn is ValueWithUnits, rLidOut is ValueWithUnits,
                         zPinLocked is ValueWithUnits, pinDia is ValueWithUnits,
                         femaleMajorD is ValueWithUnits, threadPitch is ValueWithUnits) returns Query
{
    const zAxis = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));
    const xzPlane = plane(vector(0, 0, 0) * millimeter, vector(0, -1, 0), vector(1, 0, 0));

    // 1. Main 360-deg revolved cap + continuous hole-free skirt + cylindrical dome extension + internal M30.5x2.5 boss
    //    (100% flat top Z = 246.5 mm -> build plate upside-down; 45-deg boss fillet & 45-deg internal ramp -> 0% supports!)
    const rFem        = femaleMajorD / 2;               // 15.25 mm
    const rBossOut    = rFem + 6.75 * millimeter;       // 22.00 mm (Ø 44.0 mm boss OD -> 6.75 mm solid wall)
    const zBossBot    = zLidTop - 15.0 * millimeter;    // 231.5 mm (+30.0 mm clear above 04_Tampa_IMU @ 201.5 mm)
    const zBossFillet = zLidCeil - 4.0 * millimeter;    // 237.5 mm (45-deg fillet into zLidCeil @ R = 26.0 mm)
    const rSealIn     = 108.0 * millimeter;
    const extraH      = zLidCeil - zCintaTop;

    var lidPts = [
        vector(rFem + 1.0 * millimeter,     zLidTop),
        vector(rFem,                        zLidTop - 1.0 * millimeter),
        vector(rFem,                        zBossBot + 1.0 * millimeter),
        vector(rFem + 1.0 * millimeter,     zBossBot),
        vector(rBossOut - 1.0 * millimeter, zBossBot),
        vector(rBossOut,                    zBossBot + 1.0 * millimeter),
        vector(rBossOut,                    zBossFillet),
        vector(rBossOut + 4.0 * millimeter, zLidCeil)
    ];

    if (extraH <= 0.1 * millimeter)
    {
        lidPts = append(lidPts, vector(rLidIn - 0.8 * millimeter, zCintaTop));
    }
    else
    {
        const maxRamp  = rLidIn - rSealIn; // 12.60 mm
        const rampH    = min(extraH, maxRamp);
        const rRampTop = rSealIn + rampH;
        const zRampTop = zCintaTop + rampH;

        if (extraH > maxRamp + 0.1 * millimeter)
        {
            lidPts = append(lidPts, vector(rLidIn, zLidCeil));
            lidPts = append(lidPts, vector(rLidIn, zRampTop));
        }
        else
        {
            lidPts = append(lidPts, vector(rRampTop, zLidCeil));
        }
        lidPts = append(lidPts, vector(rSealIn,                   zCintaTop));
        lidPts = append(lidPts, vector(rLidIn - 0.8 * millimeter, zCintaTop));
    }

    lidPts = append(lidPts, vector(rLidIn,                     zCintaTop - 0.8 * millimeter));
    lidPts = append(lidPts, vector(rLidIn,                     zLidBot + 1.5 * millimeter));
    lidPts = append(lidPts, vector(rLidIn + 1.2 * millimeter,  zLidBot));
    lidPts = append(lidPts, vector(rLidOut - 0.8 * millimeter, zLidBot));
    lidPts = append(lidPts, vector(rLidOut,                    zLidBot + 0.8 * millimeter));
    lidPts = append(lidPts, vector(rLidOut,                    zLidTop));
    lidPts = append(lidPts, vector(rFem + 1.0 * millimeter,    zLidTop));

    var skLid = newSketchOnPlane(context, id + "skLid", { "sketchPlane" : xzPlane });
    skPolyline(skLid, "lidProf", {
        "points" : lidPts
    });
    skSolve(skLid);
    opRevolve(context, id + "revLid", {
        "entities" : qSketchRegion(id + "skLid"),
        "axis" : zAxis,
        "angleForward" : 360 * degree
    });
    opDeleteBodies(context, id + "delSkLid", {
        "entities" : qCreatedBy(id + "skLid", EntityType.BODY)
    });

    // 2. 8x external ergonomic grip ribs (outer diameter Ø 251.2 mm -> fits Bambu X1 Carbon 256 x 256 mm!)
    var parts = [qCreatedBy(id + "revLid", EntityType.BODY)];
    for (var i = 0; i < 8; i += 1)
    {
        const ang = (16.5 + i * 45.0) * degree;
        const rad = vector(cos(ang), sin(ang), 0);
        const tan = vector(-sin(ang), cos(ang), 0);
        const isPinBoss = (i % 2 == 0);
        const halfW = isPinBoss ? 6.0 * millimeter : 3.5 * millimeter;
        const rRibOut = rLidOut + 1.0 * millimeter; // 125.6 mm -> Ø 251.2 mm

        const plRib = plane(rad * (rLidOut - 1.0 * millimeter), rad, tan);
        var skRib = newSketchOnPlane(context, id + ("skRib" ~ i), { "sketchPlane" : plRib });
        skPolyline(skRib, "rRect", {
            "points" : [
                vector(-halfW, zLidBot + 2.0 * millimeter),
                vector( halfW, zLidBot + 2.0 * millimeter),
                vector( halfW, zLidTop),
                vector(-halfW, zLidTop),
                vector(-halfW, zLidBot + 2.0 * millimeter)
            ]
        });
        skSolve(skRib);
        opExtrude(context, id + ("extRib" ~ i), {
            "entities" : qSketchRegion(id + ("skRib" ~ i)),
            "direction" : rad,
            "endBound" : BoundingType.BLIND,
            "endDepth" : (rRibOut - (rLidOut - 1.0 * millimeter))
        });
        opDeleteBodies(context, id + ("delSkRib" ~ i), {
            "entities" : qCreatedBy(id + ("skRib" ~ i), EntityType.BODY)
        });
        parts = append(parts, qCreatedBy(id + ("extRib" ~ i), EntityType.BODY));
    }

    // 3. 4x integrated inward radial bayonet locking pins + lower reinforcement gussets at 16.5, 106.5, 196.5, 286.5 deg
    //    (Zero holes through outer skirt -> 100% waterproof; lower gusset doubles shear/bending root strength!)
    const rPin = pinDia / 2;
    const gusHalfT = pinDia * 0.40; // 4.0 mm wide gusset under Ø 5.0 mm pin
    for (var k = 0; k < 4; k += 1)
    {
        const ang = (16.5 + k * 90.0) * degree;
        const rad = vector(cos(ang), sin(ang), 0);
        const n   = vector(sin(ang), -cos(ang), 0); // n x rad = +Z -> sketch (u, v) = (R, Z)

        // Main cylindrical locking pin (R = 117.6..122.0 mm) + 0.6 mm smooth entry nose bevel (R = 117.0..117.6 mm)
        fCylinder(context, id + ("intPin" ~ k), {
            "bottomCenter" : rad * 117.6 * millimeter + vector(0 * millimeter, 0 * millimeter, zPinLocked),
            "topCenter"    : rad * (rLidIn + 1.5 * millimeter) + vector(0 * millimeter, 0 * millimeter, zPinLocked),
            "radius"       : rPin
        });
        fCone(context, id + ("intTip" ~ k), {
            "bottomCenter" : rad * 117.0 * millimeter + vector(0 * millimeter, 0 * millimeter, zPinLocked),
            "topCenter"    : rad * 117.6 * millimeter + vector(0 * millimeter, 0 * millimeter, zPinLocked),
            "bottomRadius" : rPin - 0.5 * millimeter,
            "topRadius"    : rPin
        });
        parts = append(parts, qCreatedBy(id + ("intPin" ~ k), EntityType.BODY));
        parts = append(parts, qCreatedBy(id + ("intTip" ~ k), EntityType.BODY));

        // Lower root reinforcement gusset (-Z side of pin, completely clear of upper bayonet hook & zLidBot!)
        const plGus = plane(-gusHalfT * n, n, rad);
        var skPg = newSketchOnPlane(context, id + ("skPg" ~ k), { "sketchPlane" : plGus });
        skPolyline(skPg, "pg", {
            "points" : [
                vector(117.8 * millimeter, zPinLocked),
                vector(rLidIn + 1.5 * millimeter, zPinLocked),
                vector(rLidIn + 1.5 * millimeter, zPinLocked - 3.6 * millimeter),
                vector(rLidIn - 0.2 * millimeter, zPinLocked - 3.6 * millimeter),
                vector(117.8 * millimeter, zPinLocked)
            ]
        });
        skSolve(skPg);
        opExtrude(context, id + ("extPg" ~ k), {
            "entities" : qSketchRegion(id + ("skPg" ~ k)),
            "direction" : n,
            "endBound" : BoundingType.BLIND,
            "endDepth" : 2 * gusHalfT
        });
        opDeleteBodies(context, id + ("delSkPg" ~ k), {
            "entities" : qCreatedBy(id + ("skPg" ~ k), EntityType.BODY)
        });
        parts = append(parts, qCreatedBy(id + ("extPg" ~ k), EntityType.BODY));
    }

    var solid = doUnion(context, id + "lidUnion", parts);

    // 4. Internal M30.5 x 2.5 mm female ThreadCreator on central boss (zero M3 bolt holes!)
    const zMidMm = ((zBossBot + zLidTop) / 2) / millimeter;
    var femFace = findCylFace(context, solid, rFem / millimeter, zMidMm);
    TC::threadCreator(context, id + "threadFemale", {
        "refChoice" : femFace,
        "threadProfile" : TC::ThreadProfile.ANSI_STD,
        "leftHanded" : false,
        "screwfriendlyname" : "Tower_M30.5x2.5_Female",
        "majorDiameter" : femaleMajorD,
        "internalThreads" : true,
        "diameterType" : TC::DiameterType.MAJOR,
        "p" : threadPitch,
        "oppositeEnd" : false,
        "numStarts" : 1,
        "lengthType" : TC::LengthSelectionType.FULL,
        "numTurns" : 5,
        "length" : (zLidTop - zBossBot - 2.0 * millimeter),
        "taperFirstEnd" : true,
        "taperFirstEndAngle" : 45 * degree,
        "leadInPitches" : 0.75
    });

    return solid;
}

/*
 * Part 02B: 02B_Torre_Mastro_Carbono (Print UPSIDE-DOWN with Z = 278.5 mm flat on bed — 0% supports!)
 * Screws & seals directly into central M30.5x2.5 threaded boss of 02A_Tampa_Lock_Pinos via M30x2.5 male shank
 * (Z = 232.0..246.5 mm, 4.6 turns); 45-deg self-supporting conical collar (Ø 54 -> Ø 24 mm) + 4 grip fins;
 * provides 35.0 mm epoxy bonding depth (Z = 243.5..278.5 mm) for Ø 12.0 mm carbon rod + Ø 8.0 mm coaxial cable
 * pass-through + optional transverse Ø 3.2 mm M3 safety cross-pin bore at Z = 269.5 mm.
 */
function buildMastTower(context is Context, id is Id,
                        zLidTop is ValueWithUnits, zTowerTop is ValueWithUnits,
                        zRodBot is ValueWithUnits, mastDia is ValueWithUnits,
                        maleMajorD is ValueWithUnits, threadPitch is ValueWithUnits) returns Query
{
    const zAxis   = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));
    const xzPlane = plane(vector(0, 0, 0) * millimeter, vector(0, -1, 0), vector(1, 0, 0));

    const rFlange      = 27.0 * millimeter;               // Ø 54.0 mm seating flange
    const rCollar      = 12.0 * millimeter;               // Ø 24.0 mm top collar -> 5.85 mm wall around Ø 12.3 mm bore
    const rMale        = maleMajorD / 2;                  // 15.00 mm (M30 x 2.5 mm male thread)
    const rUndercut    = rMale - 1.70 * millimeter;       // 13.30 mm (clears 2.5 mm pitch root so flange seats flush!)
    const zUndercutBot = zLidTop - 2.0 * millimeter;      // 244.5 mm
    const zThreadBot   = zLidTop - 13.5 * millimeter;     // 233.0 mm (11.5 mm thread = 4.6 full turns)
    const zShankBot    = zThreadBot - 1.0 * millimeter;   // 232.0 mm (45-deg bottom lead-in chamfer)
    const zFlangeTop   = zLidTop + 4.5 * millimeter;      // 251.0 mm
    const zConeTop     = zFlangeTop + (rFlange - rCollar); // 266.0 mm (exact 45-deg cone for 0% supports upside-down!)

    // 1. Revolved threaded shank + seating flange + 45-deg conical collar
    var skTower = newSketchOnPlane(context, id + "skTower", { "sketchPlane" : xzPlane });
    skPolyline(skTower, "twProf", {
        "points" : [
            vector(0 * millimeter,             zShankBot),
            vector(rMale - 1.0 * millimeter,   zShankBot),
            vector(rMale,                      zThreadBot),
            vector(rMale,                      zUndercutBot),
            vector(rUndercut,                  zUndercutBot),
            vector(rUndercut,                  zLidTop),
            vector(rFlange - 0.8 * millimeter, zLidTop),
            vector(rFlange,                    zLidTop + 0.8 * millimeter),
            vector(rFlange,                    zFlangeTop),
            vector(rCollar,                    zConeTop),
            vector(rCollar,                    zTowerTop),
            vector(0 * millimeter,             zTowerTop),
            vector(0 * millimeter,             zShankBot)
        ]
    });
    skSolve(skTower);
    opRevolve(context, id + "revTower", {
        "entities" : qSketchRegion(id + "skTower"),
        "axis" : zAxis,
        "angleForward" : 360 * degree
    });
    opDeleteBodies(context, id + "delSkTower", {
        "entities" : qCreatedBy(id + "skTower", EntityType.BODY)
    });

    var parts = [qCreatedBy(id + "revTower", EntityType.BODY)];

    // 2. 4x structural grip fins at 45, 135, 225, 315 deg (hand torque grip for screwing + 0% supports upside-down!)
    const ribHalfT = 2.5 * millimeter; // 5.0 mm thick fin
    for (var k = 0; k < 4; k += 1)
    {
        const ang = (45.0 + k * 90.0) * degree;
        const rad = vector(cos(ang), sin(ang), 0);
        const n   = vector(sin(ang), -cos(ang), 0); // n x rad = +Z -> sketch (u,v) = (r, z)
        const pl  = plane(-ribHalfT * n, n, rad);

        var skG = newSketchOnPlane(context, id + ("skG" ~ k), { "sketchPlane" : pl });
        skPolyline(skG, "gus", {
            "points" : [
                vector(rCollar - 2.0 * millimeter, zFlangeTop - 0.5 * millimeter),
                vector(rFlange - 1.0 * millimeter, zFlangeTop - 0.5 * millimeter),
                vector(rCollar - 0.2 * millimeter, zTowerTop - 2.0 * millimeter),
                vector(rCollar - 2.0 * millimeter, zTowerTop - 2.0 * millimeter),
                vector(rCollar - 2.0 * millimeter, zFlangeTop - 0.5 * millimeter)
            ]
        });
        skSolve(skG);
        opExtrude(context, id + ("extG" ~ k), {
            "entities" : qSketchRegion(id + ("skG" ~ k)),
            "direction" : n,
            "endBound" : BoundingType.BLIND,
            "endDepth" : 2 * ribHalfT
        });
        opDeleteBodies(context, id + ("delSkG" ~ k), {
            "entities" : qCreatedBy(id + ("skG" ~ k), EntityType.BODY)
        });
        parts = append(parts, qCreatedBy(id + ("extG" ~ k), EntityType.BODY));
    }

    var solid = doUnion(context, id + "twUnion", parts);

    // 3. Cutouts: central Ø 12.3 mm carbon rod socket (35 mm deep) + 45-deg internal step + Ø 8.0 mm cable bore + bevel + cross-pin
    var cuts = [];
    const rCable = 4.0 * millimeter;
    const stepH  = mastDia / 2 - rCable; // 2.15 mm -> 45-deg internal chamfer (0% supports upside-down!)

    fCylinder(context, id + "bore", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zRodBot),
        "topCenter"    : vector(0 * millimeter, 0 * millimeter, zTowerTop + 2.0 * millimeter),
        "radius"       : mastDia / 2
    });
    cuts = append(cuts, qCreatedBy(id + "bore", EntityType.BODY));

    fCone(context, id + "boreStepCone", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zRodBot - stepH),
        "topCenter"    : vector(0 * millimeter, 0 * millimeter, zRodBot + 0.05 * millimeter),
        "bottomRadius" : rCable,
        "topRadius"    : mastDia / 2
    });
    cuts = append(cuts, qCreatedBy(id + "boreStepCone", EntityType.BODY));

    fCylinder(context, id + "cableBore", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zShankBot - 2.0 * millimeter),
        "topCenter"    : vector(0 * millimeter, 0 * millimeter, zRodBot - stepH + 0.5 * millimeter),
        "radius"       : rCable
    });
    cuts = append(cuts, qCreatedBy(id + "cableBore", EntityType.BODY));

    fCone(context, id + "bevel", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zTowerTop - 1.5 * millimeter),
        "topCenter"    : vector(0 * millimeter, 0 * millimeter, zTowerTop + 0.5 * millimeter),
        "bottomRadius" : mastDia / 2,
        "topRadius"    : mastDia / 2 + 1.2 * millimeter
    });
    cuts = append(cuts, qCreatedBy(id + "bevel", EntityType.BODY));

    // Optional transverse M3 cross-pin bore at Z = 269.5 mm (along X axis, in upper cylindrical collar above 45-deg cone)
    fCylinder(context, id + "xPin", {
        "bottomCenter" : vector(-15.0 * millimeter, 0 * millimeter, zLidTop + 23.0 * millimeter),
        "topCenter"    : vector( 15.0 * millimeter, 0 * millimeter, zLidTop + 23.0 * millimeter),
        "radius"       : 1.60 * millimeter
    });
    cuts = append(cuts, qCreatedBy(id + "xPin", EntityType.BODY));

    var towerBody = doSubtract(context, id + "twFinal", solid, cuts);

    // 4. External M30 x 2.5 mm male ThreadCreator on lower shank
    const zMidMm = ((zThreadBot + zUndercutBot) / 2) / millimeter;
    var maleFace = findCylFace(context, towerBody, rMale / millimeter, zMidMm);
    TC::threadCreator(context, id + "threadMale", {
        "refChoice" : maleFace,
        "threadProfile" : TC::ThreadProfile.ANSI_STD,
        "leftHanded" : false,
        "screwfriendlyname" : "Tower_M30x2.5_Male",
        "majorDiameter" : maleMajorD,
        "internalThreads" : false,
        "diameterType" : TC::DiameterType.MAJOR,
        "p" : threadPitch,
        "oppositeEnd" : false,
        "numStarts" : 1,
        "lengthType" : TC::LengthSelectionType.FULL,
        "numTurns" : 4,
        "length" : (zUndercutBot - zThreadBot),
        "taperFirstEnd" : true,
        "taperFirstEndAngle" : 45 * degree,
        "leadInPitches" : 0.75
    });

    return towerBody;
}

/*
 * Part 03: 03_Varao_Carbono_12mm (Ø 12.0 x 10.0 mm Hollow Carbon Tube / Rod)
 * Bonds 35.0 mm into 02A_Tampa_Lock_Pinos + 02B_Torre_Mastro_Carbono (Z = 243.5..278.5 mm),
 * and enters 10.0 mm into base_gps Ø 12.0 mm center socket at top!
 */
function buildCarbonMast(context is Context, id is Id,
                         zRodBot is ValueWithUnits, mastLen is ValueWithUnits) returns Query
{
    fCylinder(context, id + "out", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zRodBot),
        "topCenter"    : vector(0 * millimeter, 0 * millimeter, zRodBot + mastLen),
        "radius"       : 6.0 * millimeter
    });
    fCylinder(context, id + "in", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zRodBot - 1.0 * millimeter),
        "topCenter"    : vector(0 * millimeter, 0 * millimeter, zRodBot + mastLen + 1.0 * millimeter),
        "radius"       : 5.0 * millimeter
    });
    return doSubtract(context, id + "tube",
        qCreatedBy(id + "out", EntityType.BODY),
        [qCreatedBy(id + "in", EntityType.BODY)]);
}

/*
 * Part 04: 04_Vedante_Tampa_TPU (Print FLAT on Z = 189.4 mm base in TPU 90A/95A — 0% supports!)
 * Flat-base trapezoidal compression seal seated in cinta top groove (R = 110.50..113.80, Z = 189.40..191.50):
 *   - 2.90 mm wide flat bottom base (R = 110.70..113.60 mm) for rock-solid TPU bed adhesion
 *   - 1.35 mm vertical locating walls (Z = 189.40..190.75 mm)
 *   - Tapered 54-deg crown narrowing to 0.90 mm sealing ridge at Z = 192.15 mm (+0.65 mm preload compression,
 *     95% gland cross-section fill -> zero hydraulic lock when twisting lid closed)
 */
function buildTpuLidSeal(context is Context, id is Id, zCintaTop is ValueWithUnits) returns Query
{
    const zAxis   = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));
    const xzPlane = plane(vector(0, 0, 0) * millimeter, vector(0, -1, 0), vector(1, 0, 0));

    const zBase  = zCintaTop - 2.10 * millimeter; // 189.40 mm (100% flat build-plate face)
    const zWall  = zBase + 1.35 * millimeter;     // 190.75 mm
    const zCrown = zCintaTop + 0.65 * millimeter; // 192.15 mm (+0.65 mm TPU compression preload)

    var skSeal = newSketchOnPlane(context, id + "skSeal", { "sketchPlane" : xzPlane });
    skPolyline(skSeal, "dProf", {
        "points" : [
            vector(110.70 * millimeter, zBase),
            vector(113.60 * millimeter, zBase),
            vector(113.60 * millimeter, zWall),
            vector(112.60 * millimeter, zCrown),
            vector(111.70 * millimeter, zCrown),
            vector(110.70 * millimeter, zWall),
            vector(110.70 * millimeter, zBase)
        ]
    });
    skSolve(skSeal);
    opRevolve(context, id + "revSeal", {
        "entities" : qSketchRegion(id + "skSeal"),
        "axis" : zAxis,
        "angleForward" : 360 * degree
    });
    opDeleteBodies(context, id + "delSkSeal", {
        "entities" : qCreatedBy(id + "skSeal", EntityType.BODY)
    });
    return qCreatedBy(id + "revSeal", EntityType.BODY);
}
