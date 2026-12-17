FeatureScript 3112;
import(path : "onshape/std/common.fs", version : "3112.0");

/*
 * WindDragons Rover - Parametric 60 mm Ducted Underwater Thruster & Reinforced Prop
 *
 * Faithful CAD recreation matching caliper measurements & 07_Camisa_Berco_Motor interface:
 *   - 01_Ducto_Kort_74x70  : Kort nozzle (OD 74.0 mm mid -> 68.0 mm ends, ID 62.0 mm, L 70.0 mm),
 *                            7x rear oblong flow slots, integrated Ø 35.0 mm green motor housing,
 *                            3x radial struts, 49.6 x 9.6 x 4.8 mm mounting foot (fits 50x10x5 pocket
 *                            with 0.2 mm/side assembly clearance) + 2x M3 bores @ 40.0 mm pitch.
 *   - 02_Motor_Veio_Inox   : Brushless rotor bell + stainless shaft (default Ø 4.0 mm).
 *   - 03_Helice_4Pas_60mm  : True helical lofted 4-blade Kaplan prop (exact Ø 60.0 mm,
 *                            reinforced Ø 16.0 mm hub vs fragile OEM hub, printable 1.4-3.6 mm
 *                            cambered hydrofoil blades, selectable drive & CW/CCW pitch,
 *                            1-click upright build-plate orientation via propOnlyForExport).
 *   - 04_Cone_Spinner      : Frontal ogive spinner cone (Ø 16.0 mm base, cross-pin hole).
 *   - 05_Grelha_AntiAlgas  : Optional slip-on intake weed/rope guard (includeWeedGuard = true).
 *   - MC_Thruster_Base     : Mate connector centered on mounting foot top face (0, 0, +41.8 mm).
 */

export enum HubDriveType
{
    annotation { "Name" : "Cross Pin Slot + Compression" }
    CROSS_PIN_SLOT,
    annotation { "Name" : "Plain Compression Bore" }
    PLAIN_COMPRESSION,
    annotation { "Name" : "D-Shaft Flat" }
    D_SHAFT,
    annotation { "Name" : "Captive M4 Hex Nut Recess" }
    HEX_NUT_M4
}

export const DUCT_MID_OD_BOUNDS  = { (millimeter) : [66.0, 74.0, 86.0] } as LengthBoundSpec;
export const DUCT_END_OD_BOUNDS  = { (millimeter) : [64.0, 68.0, 82.0] } as LengthBoundSpec;
export const DUCT_ID_BOUNDS      = { (millimeter) : [58.0, 62.0, 74.0] } as LengthBoundSpec;
export const DUCT_LEN_BOUNDS     = { (millimeter) : [55.0, 70.0, 95.0] } as LengthBoundSpec;
export const MOTOR_OD_BOUNDS     = { (millimeter) : [28.0, 35.0, 44.0] } as LengthBoundSpec;
export const PROP_DIA_BOUNDS     = { (millimeter) : [50.0, 60.0, 70.0] } as LengthBoundSpec;
export const PROP_PITCH_BOUNDS   = { (millimeter) : [35.0, 55.0, 90.0] } as LengthBoundSpec;
export const HUB_OD_BOUNDS       = { (millimeter) : [12.0, 16.0, 22.0] } as LengthBoundSpec;
export const SHAFT_BORE_BOUNDS   = { (millimeter) : [2.0, 4.15, 6.5] } as LengthBoundSpec;
export const THICK_SCALE_BOUNDS  = { (unitless) : [0.6, 1.0, 1.5] } as RealBoundSpec;

annotation { "Feature Type Name" : "WindDragons Thruster 60mm" }
export const windDragonsThruster60mm = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Duct Mid Outer Dia (Calipers: 74 mm)" }
        isLength(definition.ductMidOD, DUCT_MID_OD_BOUNDS);

        annotation { "Name" : "Duct End Outer Dia (Calipers: 68 mm)" }
        isLength(definition.ductEndOD, DUCT_END_OD_BOUNDS);

        annotation { "Name" : "Duct Throat Inner Dia (Calipers: 62 mm)" }
        isLength(definition.ductInID, DUCT_ID_BOUNDS);

        annotation { "Name" : "Duct Total Length (Calipers: 70 mm)" }
        isLength(definition.ductLen, DUCT_LEN_BOUNDS);

        annotation { "Name" : "Motor Housing Outer Dia (Calipers: 35 mm)" }
        isLength(definition.motorOD, MOTOR_OD_BOUNDS);

        annotation { "Name" : "Propeller Diameter (Calipers: 60 mm)" }
        isLength(definition.propDia, PROP_DIA_BOUNDS);

        annotation { "Name" : "Propeller Helical Pitch" }
        isLength(definition.propPitch, PROP_PITCH_BOUNDS);

        annotation { "Name" : "Reinforced Prop Hub OD" }
        isLength(definition.hubOD, HUB_OD_BOUNDS);

        annotation { "Name" : "Prop Shaft Bore Dia (FDM fit)" }
        isLength(definition.shaftBoreDia, SHAFT_BORE_BOUNDS);

        annotation { "Name" : "Blade Thickness Multiplier" }
        isReal(definition.bladeThickScale, THICK_SCALE_BOUNDS);

        annotation { "Name" : "Hub Drive Type", "Default" : HubDriveType.CROSS_PIN_SLOT }
        definition.hubDrive is HubDriveType;

        annotation { "Name" : "Reverse Propeller Handedness (CCW)", "Default" : false }
        definition.reversePitch is boolean;

        annotation { "Name" : "Propeller Only (Flat Z=0 for STL Export)", "Default" : false }
        definition.propOnlyForExport is boolean;

        annotation { "Name" : "Include Clip-On Anti-Weed Guard", "Default" : false }
        definition.includeWeedGuard is boolean;
    }
    {
        const ductMidR  = definition.ductMidOD / 2;     // 37.0 mm
        const ductEndR  = definition.ductEndOD / 2;     // 34.0 mm
        const ductInR   = definition.ductInID / 2;      // 31.0 mm
        const ductHalfL = definition.ductLen / 2;       // 35.0 mm
        const motorR    = definition.motorOD / 2;       // 17.5 mm
        const propR     = definition.propDia / 2;       // 30.0 mm
        const hubR      = definition.hubOD / 2;         //  8.0 mm

        const xAxis = line(vector(0, 0, 0) * millimeter, vector(1, 0, 0));

        // -----------------------------------------------------------------
        // 1. 03_Helice_4Pas_60mm (Always built; optionally exported alone)
        // -----------------------------------------------------------------
        const propOut = buildReinforcedPropeller(context, id + "prop",
            propR, definition.propPitch, hubR, definition.shaftBoreDia,
            definition.bladeThickScale, definition.hubDrive, definition.reversePitch);
        nameAndColor(context, propOut, "03_Helice_4Pas_60mm", color(0.86, 0.12, 0.10));

        if (definition.propOnlyForExport)
        {
            // Rotate upright (+X thrust axis -> +Z print axis), rear hub face (X = 10.5 mm) on Z = 0
            const printCS = coordSystem(vector(10.5 * millimeter, 0 * millimeter, 0 * millimeter),
                vector(0, 1, 0), vector(1, 0, 0));
            opTransform(context, id + "placePropPrint", {
                "bodies" : propOut,
                "transform" : fromWorld(printCS)
            });
            return;
        }

        // -----------------------------------------------------------------
        // 2. 01_Ducto_Kort_74x70 (Kort duct + Ø35 motor pod + 7 slots + foot)
        // -----------------------------------------------------------------
        const footTopZ = ductMidR + 4.8 * millimeter; // +41.8 mm (0.2 mm margin in 5.0 mm pocket)
        const ductOut = buildKortDuctAndPod(context, id + "duct",
            ductMidR, ductEndR, ductInR, ductHalfL, motorR, footTopZ);
        nameAndColor(context, ductOut, "01_Ducto_Kort_74x70", color(0.42, 0.90, 0.08));

        // -----------------------------------------------------------------
        // 3. 02_Motor_Veio_Inox (Rotor bell + stainless steel shaft)
        // -----------------------------------------------------------------
        const shaftDiaNom = max(2.0 * millimeter, definition.shaftBoreDia - 0.15 * millimeter);
        const motorShaftOut = buildMotorRotorAndShaft(context, id + "motor", motorR, shaftDiaNom);
        nameAndColor(context, motorShaftOut, "02_Motor_Veio_Inox", color(0.28, 0.31, 0.36));

        // -----------------------------------------------------------------
        // 4. 04_Cone_Spinner (Red bullet spinner cone)
        // -----------------------------------------------------------------
        const spinnerOut = buildBulletSpinner(context, id + "spinner", hubR, shaftDiaNom);
        nameAndColor(context, spinnerOut, "04_Cone_Spinner", color(0.86, 0.12, 0.10));

        // -----------------------------------------------------------------
        // 5. Optional Clip-On Anti-Weed / Rope Guard Ring (05_Grelha_AntiAlgas)
        // -----------------------------------------------------------------
        if (definition.includeWeedGuard)
        {
            const guardOut = buildWeedGuard(context, id + "guard", ductEndR, ductInR, ductHalfL);
            nameAndColor(context, guardOut, "05_Grelha_AntiAlgas", color(0.16, 0.20, 0.24));
        }

        // -----------------------------------------------------------------
        // 6. Mate Connector on Mounting Foot Top Face (mates 07_Camisa_Berco_Motor)
        // -----------------------------------------------------------------
        opMateConnector(context, id + "mcBase", {
            "coordSystem" : coordSystem(vector(0 * millimeter, 0 * millimeter, footTopZ),
                vector(1, 0, 0), vector(0, 0, 1)),
            "owner" : qNthElement(qBodyType(ductOut, BodyType.SOLID), 0)
        });
        setProperty(context, {
            "entities" : qCreatedBy(id + "mcBase", EntityType.BODY),
            "propertyType" : PropertyType.NAME,
            "value" : "MC_Thruster_Base"
        });
    });

/* =========================================================================
 * HELPER FUNCTIONS
 * ========================================================================= */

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

function makeRoundedBoxZ(context is Context, id is Id,
                         xMin is ValueWithUnits, xMax is ValueWithUnits,
                         yMin is ValueWithUnits, yMax is ValueWithUnits,
                         zMin is ValueWithUnits, zMax is ValueWithUnits,
                         r is ValueWithUnits) returns Query
{
    fCuboid(context, id + "b1", {
        "corner1" : vector(xMin + r, yMin, zMin),
        "corner2" : vector(xMax - r, yMax, zMax)
    });
    fCuboid(context, id + "b2", {
        "corner1" : vector(xMin, yMin + r, zMin),
        "corner2" : vector(xMax, yMax - r, zMax)
    });
    var parts = [
        qCreatedBy(id + "b1", EntityType.BODY),
        qCreatedBy(id + "b2", EntityType.BODY)
    ];
    const cx = [xMin + r, xMax - r, xMin + r, xMax - r];
    const cy = [yMin + r, yMin + r, yMax - r, yMax - r];
    for (var i = 0; i < 4; i += 1)
    {
        fCylinder(context, id + ("c" ~ i), {
            "bottomCenter" : vector(cx[i], cy[i], zMin),
            "topCenter" : vector(cx[i], cy[i], zMax),
            "radius" : r
        });
        parts = append(parts, qCreatedBy(id + ("c" ~ i), EntityType.BODY));
    }
    return doUnion(context, id + "u", parts);
}

/* -------------------------------------------------------------------------
 * 1. Kort Duct + 7x Radial Slots + Green Ø35 Motor Housing + Foot (50x10mm)
 * ------------------------------------------------------------------------- */
function buildKortDuctAndPod(context is Context, id is Id,
                             ductMidR is ValueWithUnits, ductEndR is ValueWithUnits,
                             ductInR is ValueWithUnits, ductHalfL is ValueWithUnits,
                             motorR is ValueWithUnits, footTopZ is ValueWithUnits) returns Query
{
    const xAxis = line(vector(0, 0, 0) * millimeter, vector(1, 0, 0));
    const xyPlane = plane(vector(0, 0, 0) * millimeter, vector(0, 0, 1), vector(1, 0, 0));

    // A. Revolved Kort nozzle shroud wall (OD_mid = 74 mm, OD_end = 68 mm, ID = 62 mm, L = 70 mm)
    const lipR = min(1.5 * millimeter, (ductEndR - ductInR) / 2);
    const xLip = ductHalfL - lipR; // 33.5 mm
    const rOuterMidPt = (ductMidR + ductEndR) / 2 + 0.65 * millimeter;

    const pRearOut  = vector(-xLip, ductEndR);
    const pFrontOut = vector( xLip, ductEndR);
    const pFrontIn  = vector( xLip, ductInR);
    const pRearIn   = vector(-xLip, ductInR);

    var skDuct = newSketchOnPlane(context, id + "skDuct", { "sketchPlane" : xyPlane });
    skFitSpline(skDuct, "outerBell", {
        "points" : [
            pRearOut,
            vector(-xLip * 0.64, rOuterMidPt),
            vector(0 * millimeter, ductMidR),
            vector( xLip * 0.64, rOuterMidPt),
            pFrontOut
        ]
    });
    skArc(skDuct, "frontLip", {
        "start" : pFrontOut,
        "mid"   : vector(ductHalfL, (ductEndR + ductInR) / 2),
        "end"   : pFrontIn
    });
    skLineSegment(skDuct, "innerThroat", {
        "start" : pFrontIn,
        "end"   : pRearIn
    });
    skArc(skDuct, "rearLip", {
        "start" : pRearIn,
        "mid"   : vector(-ductHalfL, (ductEndR + ductInR) / 2),
        "end"   : pRearOut
    });
    skSolve(skDuct);

    opRevolve(context, id + "revDuct", {
        "entities" : qSketchRegion(id + "skDuct"),
        "axis" : xAxis,
        "angleForward" : 360 * degree
    });
    opDeleteBodies(context, id + "delSkDuct", {
        "entities" : qCreatedBy(id + "skDuct", EntityType.BODY)
    });
    var ductShell = qCreatedBy(id + "revDuct", EntityType.BODY);

    // B. Cut 7x rear oblong radial flow slots at k*45 deg (skip 0 deg top mounting foot)
    const slotCenterX = -13.0 * millimeter;
    const slotHalfLen = 8.0 * millimeter;   // 16.0 mm total length
    const slotHalfW   = 4.25 * millimeter;  //  8.5 mm total width
    var slotTools = [];
    for (var k = 1; k <= 7; k += 1)
    {
        const theta = (k * 45) * degree;
        const rDir = vector(0, sin(theta), cos(theta));
        const rStart = ductMidR + 6.0 * millimeter;
        const slotPlane = plane(rDir * rStart, rDir, vector(1, 0, 0));
        var skSlot = newSketchOnPlane(context, id + ("skSlot" ~ k), { "sketchPlane" : slotPlane });
        const xA = slotCenterX - slotHalfLen + slotHalfW;
        const xB = slotCenterX + slotHalfLen - slotHalfW;
        skLineSegment(skSlot, "sTop", { "start" : vector(xA, slotHalfW), "end" : vector(xB, slotHalfW) });
        skArc(skSlot, "sFront", {
            "start" : vector(xB, slotHalfW),
            "mid"   : vector(xB + slotHalfW, 0 * millimeter),
            "end"   : vector(xB, -slotHalfW)
        });
        skLineSegment(skSlot, "sBot", { "start" : vector(xB, -slotHalfW), "end" : vector(xA, -slotHalfW) });
        skArc(skSlot, "sRear", {
            "start" : vector(xA, -slotHalfW),
            "mid"   : vector(xA - slotHalfW, 0 * millimeter),
            "end"   : vector(xA, slotHalfW)
        });
        skSolve(skSlot);

        opExtrude(context, id + ("extSlot" ~ k), {
            "entities" : qSketchRegion(id + ("skSlot" ~ k)),
            "direction" : -rDir,
            "endBound" : BoundingType.BLIND,
            "endDepth" : 18.0 * millimeter // Stops at R ~ 25 mm, well clear of Ø35 motor pod
        });
        opDeleteBodies(context, id + ("delSlot" ~ k), {
            "entities" : qCreatedBy(id + ("skSlot" ~ k), EntityType.BODY)
        });
        slotTools = append(slotTools, qCreatedBy(id + ("extSlot" ~ k), EntityType.BODY));
    }
    ductShell = doSubtract(context, id + "subSlots", ductShell, slotTools);

    // C. Green Ø35.0 mm central motor housing (X = -33 .. +3 mm) with beveled rear endcap
    var skMotor = newSketchOnPlane(context, id + "skMotor", { "sketchPlane" : xyPlane });
    skPolyline(skMotor, "mProf", {
        "points" : [
            vector(-33.0, 0.0) * millimeter,
            vector(-33.0, (motorR / millimeter) - 2.0) * millimeter,
            vector(-31.0, motorR / millimeter) * millimeter,
            vector(  3.0, motorR / millimeter) * millimeter,
            vector(  3.0, (motorR / millimeter) - 2.5) * millimeter,
            vector(-26.0, (motorR / millimeter) - 2.5) * millimeter,
            vector(-26.0, 6.2) * millimeter,
            vector(  4.5, 6.2) * millimeter,
            vector(  4.5, 2.2) * millimeter,
            vector(-28.0, 2.2) * millimeter,
            vector(-28.0, 0.0) * millimeter,
            vector(-33.0, 0.0) * millimeter
        ]
    });
    skSolve(skMotor);
    opRevolve(context, id + "revMotor", {
        "entities" : qSketchRegion(id + "skMotor"),
        "axis" : xAxis,
        "angleForward" : 360 * degree
    });
    opDeleteBodies(context, id + "delSkMotor", {
        "entities" : qCreatedBy(id + "skMotor", EntityType.BODY)
    });
    var motorPod = qCreatedBy(id + "revMotor", EntityType.BODY);

    // D. 3x Streamlined radial motor struts (0 deg top wire strut, 112.5 deg, 247.5 deg)
    var partsToUnion = [ductShell, motorPod];
    const strutAngles = [0.0 * degree, 112.5 * degree, 247.5 * degree];
    const strutHalfW  = [4.5 * millimeter, 2.2 * millimeter, 2.2 * millimeter];
    for (var sIdx = 0; sIdx < 3; sIdx += 1)
    {
        var strutRaw = makeRoundedBoxZ(context, id + ("strut" ~ sIdx),
            -27.5 * millimeter, 1.0 * millimeter,
            -strutHalfW[sIdx], strutHalfW[sIdx],
            motorR - 2.5 * millimeter, ductInR + 2.5 * millimeter,
            1.8 * millimeter);
        if (sIdx > 0)
        {
            opTransform(context, id + ("rotStrut" ~ sIdx), {
                "bodies" : strutRaw,
                "transform" : rotationAround(xAxis, strutAngles[sIdx])
            });
        }
        partsToUnion = append(partsToUnion, strutRaw);
    }

    // E. Mounting saddle collar (wraps Ø74 barrel up to Z=36.9 -> clears 07_Camisa bottom face Z=37.0) + 49.6 x 9.6 mm tenon
    var footCollar = makeRoundedBoxZ(context, id + "footCollar",
        -26.5 * millimeter, 26.5 * millimeter,
        -7.2 * millimeter, 7.2 * millimeter,
        ductMidR - 5.0 * millimeter, ductMidR - 0.1 * millimeter,
        7.0 * millimeter);
    var footTenon = makeRoundedBoxZ(context, id + "footTenon",
        -24.8 * millimeter, 24.8 * millimeter,
        -4.8 * millimeter, 4.8 * millimeter,
        ductMidR - 0.8 * millimeter, footTopZ,
        4.6 * millimeter);

    partsToUnion = append(partsToUnion, footCollar);
    partsToUnion = append(partsToUnion, footTenon);

    var ductFull = doUnion(context, id + "unionDuct", partsToUnion);

    // F. Subtract 2x M3 screw holes (X = +/-20 mm) & wire exit groove on rear saddle face
    var cuts = [];
    const holeX = [-20.0 * millimeter, 20.0 * millimeter];
    for (var hi = 0; hi < 2; hi += 1)
    {
        fCylinder(context, id + ("m3Hole" ~ hi), {
            "bottomCenter" : vector(holeX[hi], 0 * millimeter, ductInR + 1.0 * millimeter),
            "topCenter" : vector(holeX[hi], 0 * millimeter, footTopZ + 1.0 * millimeter),
            "radius" : 1.6 * millimeter // Ø 3.2 mm clearance/pilot matching 07_Camisa_Berco_Motor
        });
        cuts = append(cuts, qCreatedBy(id + ("m3Hole" ~ hi), EntityType.BODY));
    }

    // Wire exit bore from rear of motor housing up behind saddle neck
    fCylinder(context, id + "wireExit", {
        "bottomCenter" : vector(-23.0 * millimeter, 0 * millimeter, motorR - 2.0 * millimeter),
        "topCenter" : vector(-23.0 * millimeter, 0 * millimeter, ductMidR + 1.5 * millimeter),
        "radius" : 2.6 * millimeter
    });
    cuts = append(cuts, qCreatedBy(id + "wireExit", EntityType.BODY));

    return doSubtract(context, id + "subDuctHoles", ductFull, cuts);
}

/* -------------------------------------------------------------------------
 * 2. Internal Brushless Rotor Bell & Stainless Shaft (02_Motor_Veio_Inox)
 * ------------------------------------------------------------------------- */
function buildMotorRotorAndShaft(context is Context, id is Id,
                                 motorR is ValueWithUnits, shaftDia is ValueWithUnits) returns Query
{
    const rotorR = max(11.0 * millimeter, motorR - 3.2 * millimeter); // ~14.3 mm
    fCylinder(context, id + "rotorBell", {
        "bottomCenter" : vector(4.8 * millimeter, 0 * millimeter, 0 * millimeter), // Clears X=4.5 mm housing boss
        "topCenter" : vector(9.8 * millimeter, 0 * millimeter, 0 * millimeter),    // Clears X=10.5 mm prop hub
        "radius" : rotorR
    });
    fCylinder(context, id + "shaft", {
        "bottomCenter" : vector(-15.0 * millimeter, 0 * millimeter, 0 * millimeter),
        "topCenter" : vector(36.0 * millimeter, 0 * millimeter, 0 * millimeter),
        "radius" : shaftDia / 2
    });
    return doUnion(context, id + "unionMotor", [
        qCreatedBy(id + "rotorBell", EntityType.BODY),
        qCreatedBy(id + "shaft", EntityType.BODY)
    ]);
}

/* -------------------------------------------------------------------------
 * 3. Reinforced 4-Blade Helical Kaplan Propeller (03_Helice_4Pas_60mm)
 *    5 radial stations on Z planes -> true 3-edge hydrofoil loft -> cylindrical trim at Ø propDia
 * ------------------------------------------------------------------------- */
function buildReinforcedPropeller(context is Context, id is Id,
                                  propR is ValueWithUnits, pitch is ValueWithUnits,
                                  hubR is ValueWithUnits, boreDia is ValueWithUnits,
                                  thickScale is number, hubDrive is HubDriveType,
                                  reversePitch is boolean) returns Query
{
    const xAxis = line(vector(0, 0, 0) * millimeter, vector(1, 0, 0));
    const xHubRear  = 10.5 * millimeter;
    const xHubFront = 24.5 * millimeter;
    const xHubMid   = (xHubRear + xHubFront) / 2; // 17.5 mm
    const pitchSign = reversePitch ? -1.0 : 1.0;

    // A. Single Lofted Blade along +Z (5 planar Z stations)
    const rFrac  = [0.22, 0.42, 0.63, 0.84, 1.05];
    const chords = [11.5, 17.5, 22.0, 23.0, 18.0]; // Broad Kaplan rounded blade outline
    const thicks = [ 3.6,  3.0,  2.4,  1.8,  1.4]; // Printable reinforced thickness
    const skews  = [ 0.0,  0.8,  2.2,  3.2,  3.8]; // Gentle Kaplan aft skew (mm)
    const sPts   = [0.0, 0.08, 0.22, 0.45, 0.72, 1.0];

    var loftSubs = [];
    var skBodies = [];

    for (var k = 0; k < 5; k += 1)
    {
        const rk = propR * rFrac[k];
        const rkMm = rk / millimeter;
        const pitchMm = pitch / millimeter;
        const chord = chords[k] * millimeter;
        const maxT  = thicks[k] * thickScale * millimeter;
        const skew  = (skews[k] * pitchSign) * millimeter;

        const beta = atan2(pitchMm, 2.0 * PI * rkMm); // Pitch angle from rotation plane Y (radians)
        // Chord vector LE->TE: LE at (+X, -Y*pitchSign), TE at (-X, +Y*pitchSign)
        const eC = vector(-sin(beta), cos(beta) * pitchSign);
        const eN = vector(cos(beta) * pitchSign, sin(beta));
        const cMid = vector(xHubMid, skew);

        var upPts = [];
        var loPts = [];
        const minHalfTE = max(0.42 * millimeter, maxT * 0.16);

        for (var j = 0; j < size(sPts); j += 1)
        {
            const s = sPts[j];
            // NACA-style thickness distribution + blunt printable TE + 4% camber
            const yt = 5.0 * maxT * (0.2969 * sqrt(s) - 0.1260 * s - 0.3516 * s * s + 0.2843 * s * s * s - 0.1015 * s * s * s * s);
            const halfT = max(yt, minHalfTE * s);
            const yc = 0.04 * chord * 4.0 * s * (1.0 - s);

            const baseP = cMid + eC * ((s - 0.5) * chord);
            upPts = append(upPts, baseP + eN * (yc + halfT));
            loPts = append(loPts, baseP + eN * (yc - halfT));
        }

        // Reverse loPts for continuous closed loop: LE -> upper -> pTE_up -> pTE_lo -> lower -> LE
        var loPtsRev = [];
        for (var j = size(loPts) - 1; j >= 0; j -= 1)
        {
            loPtsRev = append(loPtsRev, loPts[j]);
        }

        const skPlane = plane(vector(0 * millimeter, 0 * millimeter, rk), vector(0, 0, 1), vector(1, 0, 0));
        var sk = newSketchOnPlane(context, id + ("skSt" ~ k), { "sketchPlane" : skPlane });
        skFitSpline(sk, "upper", { "points" : upPts });
        skLineSegment(sk, "teCap", {
            "start" : upPts[size(upPts) - 1],
            "end"   : loPtsRev[0]
        });
        skFitSpline(sk, "lower", { "points" : loPtsRev });
        skSolve(sk);

        loftSubs = append(loftSubs, qSketchRegion(id + ("skSt" ~ k)));
        skBodies = append(skBodies, qCreatedBy(id + ("skSt" ~ k), EntityType.BODY));
    }

    opLoft(context, id + "loftBlade", {
        "profileSubqueries" : loftSubs,
        "bodyType" : ToolBodyType.SOLID
    });
    opDeleteBodies(context, id + "delBladeSk", { "entities" : qUnion(skBodies) });
    var blade0 = qCreatedBy(id + "loftBlade", EntityType.BODY);

    // Cylindrical tip trim at exact R = propR (ensures Ø 60.00 mm Kaplan tip sweep)
    fCylinder(context, id + "tipMask", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, 0 * millimeter),
        "topCenter" : vector(30.0 * millimeter, 0 * millimeter, 0 * millimeter),
        "radius" : propR
    });
    opBoolean(context, id + "trimTip", {
        "operationType" : BooleanOperationType.INTERSECTION,
        "tools" : qUnion([blade0, qCreatedBy(id + "tipMask", EntityType.BODY)])
    });
    var trimmedBlade0 = qUnion([blade0, qCreatedBy(id + "trimTip", EntityType.BODY)]);

    // 4x Circular Pattern around thrust axis X
    opPattern(context, id + "patBlades", {
        "entities" : trimmedBlade0,
        "transforms" : [
            rotationAround(xAxis,  90 * degree),
            rotationAround(xAxis, 180 * degree),
            rotationAround(xAxis, 270 * degree)
        ],
        "instanceNames" : ["b1", "b2", "b3"]
    });

    // B. Reinforced Hub Cylinder (X = 10.5 .. 24.5 mm, OD = 16.0 mm)
    fCylinder(context, id + "hubCyl", {
        "bottomCenter" : vector(xHubRear, 0 * millimeter, 0 * millimeter),
        "topCenter" : vector(xHubFront, 0 * millimeter, 0 * millimeter),
        "radius" : hubR
    });

    var propSolid = doUnion(context, id + "unionProp", [
        qCreatedBy(id + "hubCyl", EntityType.BODY),
        trimmedBlade0,
        qCreatedBy(id + "patBlades", EntityType.BODY)
    ]);

    // Smooth root fillets only along the 4 blade-to-hub intersection seams
    try silent
    {
        opFillet(context, id + "rootFillet", {
            "entities" : qCreatedBy(id + "unionProp", EntityType.EDGE),
            "radius" : 0.8 * millimeter
        });
    }

    // C. Shaft Bore & Hub Drive Cuts
    var propCuts = [];
    const boreR = boreDia / 2;

    if (hubDrive == HubDriveType.D_SHAFT)
    {
        // Circular bore minus flat chord at +Y
        fCylinder(context, id + "dCyl", {
            "bottomCenter" : vector(xHubRear - 1.0 * millimeter, 0 * millimeter, 0 * millimeter),
            "topCenter" : vector(xHubFront + 1.0 * millimeter, 0 * millimeter, 0 * millimeter),
            "radius" : boreR
        });
        fCuboid(context, id + "dClip", {
            "corner1" : vector(xHubRear - 2.0 * millimeter, boreR * 0.65, -boreR - 1.0 * millimeter),
            "corner2" : vector(xHubFront + 2.0 * millimeter, boreR + 1.0 * millimeter, boreR + 1.0 * millimeter)
        });
        var dTool = doSubtract(context, id + "makeD",
            qCreatedBy(id + "dCyl", EntityType.BODY),
            [qCreatedBy(id + "dClip", EntityType.BODY)]);
        propCuts = append(propCuts, dTool);
    }
    else
    {
        fCylinder(context, id + "shaftBore", {
            "bottomCenter" : vector(xHubRear - 1.0 * millimeter, 0 * millimeter, 0 * millimeter),
            "topCenter" : vector(xHubFront + 1.0 * millimeter, 0 * millimeter, 0 * millimeter),
            "radius" : boreR
        });
        propCuts = append(propCuts, qCreatedBy(id + "shaftBore", EntityType.BODY));

        if (hubDrive == HubDriveType.CROSS_PIN_SLOT)
        {
            // Rear cross-pin drive slot (2.2 mm wide x 2.2 mm deep inside reinforced Ø16 mm hub)
            fCuboid(context, id + "pinSlot", {
                "corner1" : vector(xHubRear - 0.5 * millimeter, -1.1 * millimeter, -5.0 * millimeter),
                "corner2" : vector(xHubRear + 2.2 * millimeter,  1.1 * millimeter,  5.0 * millimeter)
            });
            propCuts = append(propCuts, qCreatedBy(id + "pinSlot", EntityType.BODY));
        }
        else if (hubDrive == HubDriveType.HEX_NUT_M4)
        {
            // Front hexagonal recess for captive M4 locknut (7.2 mm AF, 3.4 mm deep)
            const yzFrontPlane = plane(vector(xHubFront + 0.5 * millimeter, 0 * millimeter, 0 * millimeter),
                vector(1, 0, 0), vector(0, 1, 0));
            var skHex = newSketchOnPlane(context, id + "skHex", { "sketchPlane" : yzFrontPlane });
            const rCircum = 7.2 / sqrt(3.0); // ~4.16 mm
            var hexPts = [];
            for (var hi = 0; hi < 6; hi += 1)
            {
                const a = (hi * 60) * degree;
                hexPts = append(hexPts, vector(rCircum * cos(a), rCircum * sin(a)) * millimeter);
            }
            hexPts = append(hexPts, hexPts[0]);
            skPolyline(skHex, "hex", { "points" : hexPts });
            skSolve(skHex);
            opExtrude(context, id + "extHex", {
                "entities" : qSketchRegion(id + "skHex"),
                "direction" : vector(-1, 0, 0),
                "endBound" : BoundingType.BLIND,
                "endDepth" : 4.0 * millimeter
            });
            opDeleteBodies(context, id + "delSkHex", { "entities" : qCreatedBy(id + "skHex", EntityType.BODY) });
            propCuts = append(propCuts, qCreatedBy(id + "extHex", EntityType.BODY));
        }
    }

    return doSubtract(context, id + "cutPropBore", propSolid, propCuts);
}

/* -------------------------------------------------------------------------
 * 4. Red Bullet Spinner Cone (04_Cone_Spinner)
 * ------------------------------------------------------------------------- */
function buildBulletSpinner(context is Context, id is Id,
                            hubR is ValueWithUnits, shaftDia is ValueWithUnits) returns Query
{
    const xAxis = line(vector(0, 0, 0) * millimeter, vector(1, 0, 0));
    const xyPlane = plane(vector(0, 0, 0) * millimeter, vector(0, 0, 1), vector(1, 0, 0));
    const xBase = 24.5 * millimeter;
    const xTip  = 42.5 * millimeter;

    const spBoreR = shaftDia / 2 + 0.05 * millimeter; // Exact clearance on shaft (0 interference)
    var skSp = newSketchOnPlane(context, id + "skSp", { "sketchPlane" : xyPlane });
    skPolyline(skSp, "spBase", {
        "points" : [
            vector(xTip, 0 * millimeter),
            vector(38.5 * millimeter, 0 * millimeter),
            vector(38.5 * millimeter, spBoreR),
            vector(xBase, spBoreR),
            vector(xBase, hubR)
        ]
    });
    skFitSpline(skSp, "spOgive", {
        "points" : [
            vector(xBase, hubR),
            vector(30.5 * millimeter, hubR * 0.84),
            vector(36.5 * millimeter, hubR * 0.50),
            vector(40.8 * millimeter, 2.0 * millimeter),
            vector(xTip, 0 * millimeter)
        ]
    });
    skSolve(skSp);
    opRevolve(context, id + "revSp", {
        "entities" : qSketchRegion(id + "skSp"),
        "axis" : xAxis,
        "angleForward" : 360 * degree
    });
    opDeleteBodies(context, id + "delSkSp", { "entities" : qCreatedBy(id + "skSp", EntityType.BODY) });
    var spSolid = qCreatedBy(id + "revSp", EntityType.BODY);

    // Transverse tightening pin hole (visible on front red spinner cone in photo)
    fCylinder(context, id + "spCrossHole", {
        "bottomCenter" : vector(36.0 * millimeter, -hubR - 1.0 * millimeter, 0 * millimeter),
        "topCenter" : vector(36.0 * millimeter,  hubR + 1.0 * millimeter, 0 * millimeter),
        "radius" : 1.3 * millimeter
    });
    return doSubtract(context, id + "cutSpHole", spSolid, [qCreatedBy(id + "spCrossHole", EntityType.BODY)]);
}

/* -------------------------------------------------------------------------
 * 5. Optional Slip-On Anti-Weed / Rope Guard Ring (05_Grelha_AntiAlgas)
 * ------------------------------------------------------------------------- */
function buildWeedGuard(context is Context, id is Id,
                        ductEndR is ValueWithUnits, ductInR is ValueWithUnits,
                        ductHalfL is ValueWithUnits) returns Query
{
    const xAxis = line(vector(0, 0, 0) * millimeter, vector(1, 0, 0));
    const xyPlane = plane(vector(0, 0, 0) * millimeter, vector(0, 0, 1), vector(1, 0, 0));
    const rOuterRim = ductEndR + 2.2 * millimeter;
    const xClipBack = ductHalfL - 10.0 * millimeter;
    const xFrontRim = ductHalfL + 2.0 * millimeter;

    // Outer slip-on sleeve + 44 mm front nose ring
    var skRim = newSketchOnPlane(context, id + "skRim", { "sketchPlane" : xyPlane });
    skPolyline(skRim, "rimProf", {
        "points" : [
            vector(xClipBack, ductEndR + 1.2 * millimeter),
            vector(xClipBack, rOuterRim),
            vector(xFrontRim, rOuterRim),
            vector(xFrontRim, ductInR),
            vector(ductHalfL + 0.3 * millimeter, ductInR),
            vector(ductHalfL + 0.3 * millimeter, ductEndR + 0.25 * millimeter),
            vector(xClipBack, ductEndR + 1.2 * millimeter)
        ]
    });
    skSolve(skRim);
    opRevolve(context, id + "revRim", {
        "entities" : qSketchRegion(id + "skRim"),
        "axis" : xAxis,
        "angleForward" : 360 * degree
    });
    opDeleteBodies(context, id + "delSkRim", { "entities" : qCreatedBy(id + "skRim", EntityType.BODY) });

    fCylinder(context, id + "noseHub", {
        "bottomCenter" : vector(xFrontRim + 6.5 * millimeter, 0 * millimeter, 0 * millimeter),
        "topCenter" : vector(xFrontRim + 9.0 * millimeter, 0 * millimeter, 0 * millimeter),
        "radius" : 7.5 * millimeter
    });

    var parts = [
        qCreatedBy(id + "revRim", EntityType.BODY),
        qCreatedBy(id + "noseHub", EntityType.BODY)
    ];

    // 4x streamlined conical vanes clearing spinner tip cleanly
    const vanePlane = plane(vector(0 * millimeter, -0.8 * millimeter, 0 * millimeter), vector(0, 1, 0), vector(1, 0, 0));
    var skVane = newSketchOnPlane(context, id + "skVane", { "sketchPlane" : vanePlane });
    skPolyline(skVane, "vProf", {
        "points" : [
            vector(xFrontRim - 1.5 * millimeter, ductInR - 0.5 * millimeter),
            vector(xFrontRim + 0.5 * millimeter, ductInR + 0.5 * millimeter),
            vector(xFrontRim + 8.8 * millimeter, 6.0 * millimeter),
            vector(xFrontRim + 6.6 * millimeter, 6.0 * millimeter),
            vector(xFrontRim - 1.5 * millimeter, ductInR - 0.5 * millimeter)
        ]
    });
    skSolve(skVane);
    opExtrude(context, id + "extVane", {
        "entities" : qSketchRegion(id + "skVane"),
        "direction" : vector(0, 1, 0),
        "endBound" : BoundingType.BLIND,
        "endDepth" : 1.6 * millimeter
    });
    opDeleteBodies(context, id + "delSkVane", { "entities" : qCreatedBy(id + "skVane", EntityType.BODY) });
    var vane0 = qCreatedBy(id + "extVane", EntityType.BODY);
    opTransform(context, id + "rotV0", { "bodies" : vane0, "transform" : rotationAround(xAxis, 45 * degree) });
    opPattern(context, id + "patVanes", {
        "entities" : vane0,
        "transforms" : [
            rotationAround(xAxis,  90 * degree),
            rotationAround(xAxis, 180 * degree),
            rotationAround(xAxis, 270 * degree)
        ],
        "instanceNames" : ["v1", "v2", "v3"]
    });
    parts = append(parts, vane0);
    parts = append(parts, qCreatedBy(id + "patVanes", EntityType.BODY));

    return doUnion(context, id + "unionGuard", parts);
}
