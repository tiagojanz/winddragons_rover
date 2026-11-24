FeatureScript 3112;
import(path : "onshape/std/common.fs", version : "3112.0");
GPS_HOUSING::import(path : "45d1df85d4263d74afc6e15c", version : "");
TC::import(path : "6b640a407d78066bd5e41c7a/845d049782179b9faee8b6e6/c953720c264ce001f1a82dc1", version : "b3ae84cf8f7b4c6a59cdc7d5");

/*
 * WindDragons Rover — Straight Vertical Inline GPS Housing + Contactless Coaxial Anemometer
 * Derives base_gps & tampa_gps live from "GPS housing" (45d1df85d4263d74afc6e15c).
 *
 * Vertical Inline Stack (Top -> Bottom, zero external arches, zero 90-deg bends, zero supports):
 *   TOP    : 04_Catavento_Equilibrado_Base (360 deg clear wind on 1x 6001 12x28x8 mm ZrO2 bearing)
 *   MIDDLE : 01B_Capsula_Base + 02_Capsula_Tampa_Torre (compact Ø37.2 mm IP68 capsule via M33.8x1.0 ThreadCreator + Ø31x1.5 mm O-ring, ANEMO_SUB F.Cu up @ pcbZ=93.0 mm)
 *   BOTTOM : 03A/03B/03C/03D Modular Support-Free 3-Cup Rotor (on 2x 6800 10x19x5 mm ZrO2 bearings)
 *   DOME   : 01A_Tampa_GPS_Coluna (tampa_gps 100% original threads + M7.5x1.0 LH ThreadCreator + straight Ø3.8 mm central bore)
 */

export const PCB_Z_BOUNDS      = { (millimeter) : [88.0, 93.0, 120.0] } as LengthBoundSpec;
export const MAG_DIR_BOUNDS    = { (millimeter) : [3.0, 6.2, 15.0] } as LengthBoundSpec;
export const MAG_SPD_BOUNDS    = { (millimeter) : [2.0, 4.2, 10.0] } as LengthBoundSpec;
export const BRG_6800_BOUNDS   = { (millimeter) : [16.0, 19.15, 28.0] } as LengthBoundSpec;
export const BRG_6001_BOUNDS   = { (millimeter) : [24.0, 28.15, 36.0] } as LengthBoundSpec;
export const CUP_D_BOUNDS      = { (millimeter) : [20.0, 36.0, 70.0] } as LengthBoundSpec;
export const ARM_R_BOUNDS      = { (millimeter) : [25.0, 45.0, 110.0] } as LengthBoundSpec;
export const NOSE_L_BOUNDS     = { (millimeter) : [22.0, 35.0, 55.0] } as LengthBoundSpec;

annotation { "Feature Type Name" : "WindDragons GPS + Anemometer" }
export const windDragonsGpsAnemometer = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Include Regatta Guard Cage (05)", "Default" : true }
        definition.includeGuardCage is boolean;

        annotation { "Name" : "Include Reference Hardware", "Default" : true }
        definition.includeReferenceHardware is boolean;

        annotation { "Name" : "Layout de Impressao 3D (Rotor)", "Default" : false }
        definition.rotorPrintLayout is boolean;

        annotation { "Name" : "Anemometer PCB Center Z" }
        isLength(definition.pcbZ, PCB_Z_BOUNDS);

        annotation { "Name" : "Diametric Magnet Pocket Dia" }
        isLength(definition.magDirD, MAG_DIR_BOUNDS);

        annotation { "Name" : "Speed Magnet Pocket Dia" }
        isLength(definition.magSpdD, MAG_SPD_BOUNDS);

        annotation { "Name" : "Rotor Bearing 6800 OD (10x19x5)" }
        isLength(definition.brg6800OD, BRG_6800_BOUNDS);

        annotation { "Name" : "Vane Bearing 6001 OD (12x28x8)" }
        isLength(definition.brg6001OD, BRG_6001_BOUNDS);

        annotation { "Name" : "Cup Outer Dia" }
        isLength(definition.cupD, CUP_D_BOUNDS);

        annotation { "Name" : "Cup Arm Radius" }
        isLength(definition.cupArmR, ARM_R_BOUNDS);

        annotation { "Name" : "Vane Counterweight Nose Length" }
        isLength(definition.noseLen, NOSE_L_BOUNDS);
    }
    {
        const z0 = definition.pcbZ;

        // 1. Live-derive base_gps & tampa_gps from "GPS housing"
        var gpsCtx = GPS_HOUSING::build();
        opMergeContexts(context, id + "gpsImport", { "contextFrom" : gpsCtx });

        var importedBodies = evaluateQuery(context, qCreatedBy(id + "gpsImport", EntityType.BODY));
        var baseGpsQ = qNothing();
        var tampaGpsQ = qNothing();
        for (var b in importedBodies)
        {
            var bb = evBox3d(context, { "topology" : b, "tight" : true });
            if (bb.minCorner[2] < 5.0 * millimeter)
            {
                baseGpsQ = b;
            }
            else if (bb.maxCorner[2] > 40.0 * millimeter)
            {
                tampaGpsQ = b;
            }
        }
        nameAndColor(context, baseGpsQ, "00_Base_GPS_Original", color(0.55, 0.75, 0.90));

        // 2. Derived tampa_gps + straight central hollow 6800 column (threads 100% untouched)
        var p1a = buildGpsLidColumn(context, id + "p01a_col", tampaGpsQ, z0);
        nameAndColor(context, p1a, "01A_Tampa_GPS_Coluna", color(0.95, 0.96, 0.97));

        // 3. Middle Cylindrical IP68 PCB Capsule Base (M7.5x1.0 LH socket onto 01A, male ThreadCreator M38.4x1.5)
        var p1b = buildCapsuleBase(context, id + "p01b_base", z0);
        nameAndColor(context, p1b, "01B_Capsula_Base", color(0.89, 0.92, 0.96));

        // 4. Cylindrical Screw-On Capsule Lid + Top 6001 Bearing Turret (internal ThreadCreator M38.4x1.5)
        var p2 = buildCapsuleLidTurret(context, id + "p02_lid", z0);
        nameAndColor(context, p2, "02_Capsula_Tampa_Torre", color(0.82, 0.87, 0.94));

        // 5. Lower Modular Support-Free 3-Cup Rotor (on 2x 6800 bearings)
        var rotor = buildLowerModularRotor(context, id + "p03_rotor", z0, definition.magSpdD, definition.brg6800OD,
                                           definition.cupD, definition.cupArmR, definition.rotorPrintLayout);
        nameAndColor(context, rotor.hub, "03A_Rotor_Cubo_Imanes", color(0.95, 0.45, 0.12));
        for (var i = 0; i < 3; i += 1)
        {
            nameAndColor(context, rotor.arms[i], "03B_Rotor_Concha_" ~ (i + 1), color(0.99, 0.62, 0.18));
        }
        nameAndColor(context, rotor.ring, "03C_Rotor_Anel_Trava", color(0.92, 0.93, 0.95));
        nameAndColor(context, rotor.spacer, "03D_Espacador_6800", color(0.96, 0.78, 0.35));

        // 6. Top 360-deg Unobstructed Balanced Wind Vane (on 1x 6001 12x28x8 mm bearing)
        var p4 = buildTopBalancedVane(context, id + "p04_vane", z0, definition.magDirD, definition.brg6001OD, definition.noseLen);
        nameAndColor(context, p4, "04_Catavento_Equilibrado_Base", color(0.10, 0.56, 0.90));

        // 7. Optional Lower Regatta Guard Cage (protects 3-cup rotor while leaving top vane unobstructed)
        if (definition.includeGuardCage)
        {
            var p5 = buildLowerGuardCage(context, id + "p05_cage", z0, definition.cupArmR, definition.cupD);
            nameAndColor(context, p5, "05_Gaiola_Guarda_Regata", color(0.92, 0.93, 0.95));
        }

        if (definition.includeReferenceHardware)
        {
            buildReferenceHardware(context, id + "ref_hw", z0);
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
        if (abs(c.radius / millimeter - targetRmm) < 0.08 && abs(zMid - targetZMidMm) < 0.6)
        {
            return f;
        }
    }
    throw regenError("Cylinder face not found for ThreadCreator");
}

/*
 * Part 01A: tampa_gps + Straight Hollow Central Column (6800 shaft + M7.5x1.0 LH ThreadCreator + Ø3.8 mm bore)
 */
function buildGpsLidColumn(context is Context, id is Id, tampaGpsQ is Query, z0 is ValueWithUnits) returns Query
{
    const zVal = z0 / millimeter;
    const zAxis = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));

    // Base collar on flat roof center (Z = 42.4..55.5 mm, OD=14.0 mm)
    fCylinder(context, id + "baseCollar", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, 42.4 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, 55.5 * millimeter),
        "radius" : 7.0 * millimeter
    });
    // Straight 6800 bearing shaft (OD = 9.95 mm, carries 2x 6800 bearings at Z=56..61 & Z=75..80)
    fCylinder(context, id + "shaft6800", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, 55.0 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, z0 - 12.5 * millimeter),
        "radius" : 4.975 * millimeter
    });
    // Undercut thread relief above shaft6800 shoulder (R=3.10 mm, overlaps stud bottom by 0.2 mm)
    fCylinder(context, id + "spigotRelief", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, z0 - 12.8 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, z0 - 11.2 * millimeter),
        "radius" : 3.10 * millimeter
    });

    var baseSolid = doUnion(context, id + "colUnion", [
        tampaGpsQ,
        qCreatedBy(id + "baseCollar", EntityType.BODY),
        qCreatedBy(id + "shaft6800", EntityType.BODY),
        qCreatedBy(id + "spigotRelief", EntityType.BODY)
    ]);

    // Straight vertical Ø3.8 mm cable bore from inside dry GPS chamber up to thread relief
    fCylinder(context, id + "wireBore", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, 40.5 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, z0 - 11.0 * millimeter),
        "radius" : 1.9 * millimeter
    });
    var colLower = doSubtract(context, id + "lowerCut", baseSolid, [qCreatedBy(id + "wireBore", EntityType.BODY)]);

    // Threaded hollow M7.5x1.0 LH stud (rotated -202.5 deg before union to match 01B helix phase at 0 deg Proa!)
    fCylinder(context, id + "studOut", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, z0 - 11.4 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, z0 - 3.8 * millimeter),
        "radius" : 3.75 * millimeter
    });
    fCylinder(context, id + "studIn", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, z0 - 11.6 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, z0 - 3.6 * millimeter),
        "radius" : 1.9 * millimeter
    });
    var studBody = doSubtract(context, id + "studBore", qCreatedBy(id + "studOut", EntityType.BODY), [qCreatedBy(id + "studIn", EntityType.BODY)]);

    var colThreadFace = findCylFace(context, studBody, 3.75, zVal - 7.6);
    TC::threadCreator(context, id + "threadCol", {
        "refChoice" : colThreadFace,
        "threadProfile" : TC::ThreadProfile.ANSI_STD,
        "leftHanded" : true,
        "screwfriendlyname" : "M7.5x1.0_LH_Col",
        "majorDiameter" : 7.5 * millimeter,
        "internalThreads" : false,
        "diameterType" : TC::DiameterType.MAJOR,
        "p" : 1.0 * millimeter,
        "oppositeEnd" : false,
        "numStarts" : 1,
        "lengthType" : TC::LengthSelectionType.FULL,
        "numTurns" : 7,
        "length" : 7.6 * millimeter,
        "taperFirstEnd" : true,
        "taperFirstEndAngle" : 45 * degree,
        "leadInPitches" : 0.75
    });

    opTransform(context, id + "alignColThread", {
        "bodies" : studBody,
        "transform" : rotationAround(zAxis, -202.5 * degree)
    });

    return doUnion(context, id + "final", [colLower, studBody]);
}

/*
 * Part 01B: Middle Compact Ø37.2 mm IP68 PCB Capsule Base (M7.5x1.0 LH socket + M33.8x1.0 male ThreadCreator + Ø31x1.5 O-ring)
 */
function buildCapsuleBase(context is Context, id is Id, z0 is ValueWithUnits) returns Query
{
    const zVal = z0 / millimeter;
    const zAxis = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));

    // Bottom threaded socket collar (OD = 9.9 mm, 0.1 mm axial gap above 01A shoulder at z0-12.5)
    fCylinder(context, id + "sockCollar", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, z0 - 12.4 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, z0 - 3.0 * millimeter),
        "radius" : 4.95 * millimeter
    });

    // Compact Ø37.2 mm IP68 capsule base: anti-splash skirt around 03A + O-ring groove (R=15.85) + M33.8x1.0 cylinder (R=16.90)
    var cupSk = newSketchOnPlane(context, id + "cupSk", {
        "sketchPlane" : plane(vector(0, 0, 0) * millimeter, vector(0, -1, 0), vector(1, 0, 0))
    });
    skPolyline(cupSk, "cupPoly", {
        "points" : [
            vector(0.0, zVal - 3.4) * millimeter,
            vector(14.5, zVal - 3.4) * millimeter,
            vector(14.5, zVal - 8.8) * millimeter,
            vector(18.0, zVal - 8.8) * millimeter,
            vector(18.6, zVal - 8.2) * millimeter,
            vector(18.6, zVal - 7.4) * millimeter,
            vector(15.85, zVal - 7.4) * millimeter,
            vector(15.85, zVal - 5.5) * millimeter,
            vector(16.10, zVal - 5.5) * millimeter,
            vector(16.10, zVal - 4.9) * millimeter,
            vector(16.90, zVal - 4.9) * millimeter,
            vector(16.90, zVal - 1.5) * millimeter,
            vector(16.35, zVal - 1.5) * millimeter,
            vector(16.35, zVal - 0.2) * millimeter,
            vector(0.0, zVal - 0.2) * millimeter,
            vector(0.0, zVal - 3.4) * millimeter
        ]
    });
    skSolve(cupSk);
    opRevolve(context, id + "cupRev", {
        "entities" : qSketchRegion(id + "cupSk"),
        "axis" : zAxis,
        "angleForward" : 360 * degree
    });
    opDeleteBodies(context, id + "delCupSk", {
        "entities" : qCreatedBy(id + "cupSk", EntityType.BODY)
    });

    var solid = doUnion(context, id + "baseUnion", [
        qCreatedBy(id + "cupRev", EntityType.BODY),
        qCreatedBy(id + "sockCollar", EntityType.BODY)
    ]);

    var cuts = [];
    // Bottom cylindrical socket bore (R = 3.75 mm for M7.5x1.0 LH internal ThreadCreator)
    fCylinder(context, id + "sockCyl", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, z0 - 12.8 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, z0 - 3.4 * millimeter),
        "radius" : 3.75 * millimeter
    });
    cuts = append(cuts, qCreatedBy(id + "sockCyl", EntityType.BODY));

    // Straight wire bore into pod + shallow wire trench below ANEMO_SUB B.Cu (J_WIND_SUB @ X=-13.8)
    fCylinder(context, id + "wireEntry", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, z0 - 3.6 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, z0 - 1.4 * millimeter),
        "radius" : 1.9 * millimeter
    });
    cuts = append(cuts, qCreatedBy(id + "wireEntry", EntityType.BODY));

    fCuboid(context, id + "wireTrench", {
        "corner1" : vector(-15.4 * millimeter, -2.3 * millimeter, z0 - 2.6 * millimeter),
        "corner2" : vector(2.3 * millimeter, 2.3 * millimeter, z0 - 1.4 * millimeter)
    });
    cuts = append(cuts, qCreatedBy(id + "wireTrench", EntityType.BODY));

    // Drop-in keyed ANEMO_SUB PCB nest (B.Cu @ z0-1.6, F.Cu @ z0 facing +Z, ceiling @ z0+2.2)
    fCuboid(context, id + "pcbPocket", {
        "corner1" : vector(-15.45 * millimeter, -4.85 * millimeter, z0 - 1.6 * millimeter),
        "corner2" : vector(10.25 * millimeter, 4.85 * millimeter, z0 + 2.2 * millimeter)
    });
    cuts = append(cuts, qCreatedBy(id + "pcbPocket", EntityType.BODY));

    var baseBody = doSubtract(context, id + "podCut", solid, cuts);

    // Internal M7.5 x 1.0 mm Left-Hand ThreadCreator locking 01B onto 01A
    var sockFace = findCylFace(context, baseBody, 3.75, zVal - 7.9);
    TC::threadCreator(context, id + "threadSocket", {
        "refChoice" : sockFace,
        "threadProfile" : TC::ThreadProfile.ANSI_STD,
        "leftHanded" : true,
        "screwfriendlyname" : "M7.5x1.0_LH_Base",
        "majorDiameter" : 7.5 * millimeter,
        "internalThreads" : true,
        "diameterType" : TC::DiameterType.MAJOR,
        "p" : 1.0 * millimeter,
        "oppositeEnd" : false,
        "numStarts" : 1,
        "lengthType" : TC::LengthSelectionType.FULL,
        "numTurns" : 9,
        "length" : 9.0 * millimeter,
        "taperFirstEnd" : true,
        "taperFirstEndAngle" : 45 * degree,
        "leadInPitches" : 0.75
    });

    // External ThreadCreator M33.8 x 1.0 mm (above 0.6 mm undercut relief Z=z0-5.5..z0-4.9)
    var extFace = findCylFace(context, baseBody, 16.9, zVal - 3.2);
    TC::threadCreator(context, id + "threadMale", {
        "refChoice" : extFace,
        "threadProfile" : TC::ThreadProfile.ANSI_STD,
        "leftHanded" : false,
        "screwfriendlyname" : "M33.8x1.0_Base",
        "majorDiameter" : 33.8 * millimeter,
        "internalThreads" : false,
        "diameterType" : TC::DiameterType.MAJOR,
        "p" : 1.0 * millimeter,
        "oppositeEnd" : false,
        "numStarts" : 1,
        "lengthType" : TC::LengthSelectionType.FULL,
        "numTurns" : 3,
        "length" : 3.4 * millimeter,
        "taperFirstEnd" : true,
        "taperFirstEndAngle" : 45 * degree,
        "leadInPitches" : 0.75
    });

    return baseBody;
}

/*
 * Part 02: Screw-On Compact Ø37.2 mm Capsule Lid + Top 6001 Bearing Turret (M33.8x1.0 internal ThreadCreator)
 */
function buildCapsuleLidTurret(context is Context, id is Id, z0 is ValueWithUnits) returns Query
{
    const zVal = z0 / millimeter;
    const zAxis = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));

    var lidSk = newSketchOnPlane(context, id + "lidSk", {
        "sketchPlane" : plane(vector(0, 0, 0) * millimeter, vector(0, -1, 0), vector(1, 0, 0))
    });
    skPolyline(lidSk, "lidPoly", {
        "points" : [
            vector(0.0, zVal + 2.2) * millimeter,
            vector(17.05, zVal + 2.2) * millimeter,
            vector(17.05, zVal - 1.1) * millimeter,
            vector(16.90, zVal - 1.1) * millimeter,
            vector(16.90, zVal - 5.5) * millimeter,
            vector(17.05, zVal - 5.5) * millimeter,
            vector(17.05, zVal - 7.3) * millimeter,
            vector(18.60, zVal - 7.3) * millimeter,
            vector(18.60, zVal + 2.4) * millimeter,
            vector(17.80, zVal + 3.2) * millimeter,
            vector(7.5, zVal + 3.2) * millimeter,
            vector(7.5, zVal + 4.4) * millimeter,
            vector(5.975, zVal + 4.4) * millimeter,
            vector(5.975, zVal + 13.4) * millimeter,
            vector(4.05, zVal + 13.4) * millimeter,
            vector(4.05, zVal + 3.2) * millimeter,
            vector(0.0, zVal + 3.2) * millimeter,
            vector(0.0, zVal + 2.2) * millimeter
        ]
    });
    skSolve(lidSk);
    opRevolve(context, id + "lidRev", {
        "entities" : qSketchRegion(id + "lidSk"),
        "axis" : zAxis,
        "angleForward" : 360 * degree
    });
    opDeleteBodies(context, id + "delLidSk", {
        "entities" : qCreatedBy(id + "lidSk", EntityType.BODY)
    });

    var lidBody = qCreatedBy(id + "lidRev", EntityType.BODY);

    // Internal ThreadCreator M33.8 x 1.0 mm (FULL length across Z=z0-5.5..z0-1.1)
    var intFace = findCylFace(context, lidBody, 16.9, zVal - 3.3);
    TC::threadCreator(context, id + "threadFemale", {
        "refChoice" : intFace,
        "threadProfile" : TC::ThreadProfile.ANSI_STD,
        "leftHanded" : false,
        "screwfriendlyname" : "M33.8x1.0_Lid",
        "majorDiameter" : 33.8 * millimeter,
        "internalThreads" : true,
        "diameterType" : TC::DiameterType.MAJOR,
        "p" : 1.0 * millimeter,
        "oppositeEnd" : false,
        "numStarts" : 1,
        "lengthType" : TC::LengthSelectionType.FULL,
        "numTurns" : 4,
        "length" : 4.4 * millimeter,
        "taperFirstEnd" : true,
        "taperFirstEndAngle" : 45 * degree,
        "leadInPitches" : 0.75
    });

    // Align female helix phase with male thread on 01B (0-collision window at 300.0 deg)
    opTransform(context, id + "alignPhase", {
        "bodies" : lidBody,
        "transform" : rotationAround(zAxis, 300.0 * degree)
    });

    return lidBody;
}

/*
 * Part 03 (Modular Support-Free Lower Rotor on 2x 6800 10x19x5 mm ZrO2 Bearings):
 *   - 03A_Rotor_Cubo_Imanes (prints upright on Z=55 mm with 45 deg roof & open-bottom L-sockets)
 *   - 3x 03B_Rotor_Concha (prints flat on Y=-2.25 mm with 45 deg conical cup)
 *   - 03C_Rotor_Anel_Trava (bottom locking ring with 3x M2.5 screws)
 *   - 03D_Espacador_6800 (spacer tube separating lower & upper 6800 bearings)
 */
function buildLowerModularRotor(context is Context, id is Id, z0 is ValueWithUnits, magSpdD is ValueWithUnits,
                                brg6800OD is ValueWithUnits, cupD is ValueWithUnits, cupArmR is ValueWithUnits,
                                printLayout is boolean) returns map
{
    const zVal = z0 / millimeter;
    const brgR = (brg6800OD / millimeter) / 2.0; // 9.575 mm
    const zAxis = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));
    const hubBot = 55.0;
    const hubTop = zVal - 4.0; // 89.0 mm (0.8 mm below 01B pod bottom 89.8)
    const sockTop = 62.4;

    // 1. 03A_Rotor_Cubo_Imanes via 45 deg support-free upright revolve
    var hubSk = newSketchOnPlane(context, id + "hubSk", {
        "sketchPlane" : plane(vector(0, 0, 0) * millimeter, vector(0, -1, 0), vector(1, 0, 0))
    });
    skPolyline(hubSk, "hubPoly", {
        "points" : [
            vector(brgR, hubBot) * millimeter,
            vector(15.5, hubBot) * millimeter,
            vector(15.5, 79.0) * millimeter,
            vector(13.5, 81.0) * millimeter,
            vector(13.5, hubTop) * millimeter,
            vector(5.2, hubTop) * millimeter,
            vector(5.2, 84.575) * millimeter,
            vector(brgR, 80.2) * millimeter,
            vector(brgR, hubBot) * millimeter
        ]
    });
    skSolve(hubSk);
    opRevolve(context, id + "hubRev", {
        "entities" : qSketchRegion(id + "hubSk"),
        "axis" : zAxis,
        "angleForward" : 360 * degree
    });
    opDeleteBodies(context, id + "delHubSk", {
        "entities" : qCreatedBy(id + "hubSk", EntityType.BODY)
    });

    var hubCuts = [];
    // 2x top axial speed magnet pockets (Z = hubTop - 2.15 .. hubTop + 0.5 mm at X = +-8.0 mm)
    for (var side in [-8.0, 8.0])
    {
        var tag = side > 0 ? "magP" : "magM";
        fCylinder(context, id + tag, {
            "bottomCenter" : vector(side, 0.0, hubTop - 2.15) * millimeter,
            "topCenter" : vector(side, 0.0, hubTop + 0.5) * millimeter,
            "radius" : magSpdD / 2
        });
        hubCuts = append(hubCuts, qCreatedBy(id + tag, EntityType.BODY));
    }

    // 3x open-bottom L-hook sockets + 3x M2.5 screw pilot holes
    for (var k = 0; k < 3; k += 1)
    {
        var sId = id + ("sock" ~ k);
        fCuboid(context, sId + "rad", {
            "corner1" : vector(13.2, -2.45, hubBot - 0.5) * millimeter,
            "corner2" : vector(16.2, 1.95, sockTop) * millimeter
        });
        fCuboid(context, sId + "lpk", {
            "corner1" : vector(11.6, -2.45, hubBot - 0.5) * millimeter,
            "corner2" : vector(13.4, 4.15, sockTop) * millimeter
        });
        var sQ = doUnion(context, sId + "u", [qCreatedBy(sId + "rad", EntityType.BODY), qCreatedBy(sId + "lpk", EntityType.BODY)]);
        if (k > 0)
        {
            opTransform(context, sId + "rot", {
                "bodies" : sQ,
                "transform" : rotationAround(zAxis, (120 * k) * degree)
            });
        }
        hubCuts = append(hubCuts, sQ);

        var ang = (60 + 120 * k) * degree;
        fCylinder(context, id + ("hubScrew" ~ k), {
            "bottomCenter" : vector(13.2 * cos(ang), 13.2 * sin(ang), hubBot - 0.5) * millimeter,
            "topCenter" : vector(13.2 * cos(ang), 13.2 * sin(ang), 62.5) * millimeter,
            "radius" : 1.1 * millimeter
        });
        hubCuts = append(hubCuts, qCreatedBy(id + ("hubScrew" ~ k), EntityType.BODY));
    }
    var hubBody = doSubtract(context, id + "hubFinal", qCreatedBy(id + "hubRev", EntityType.BODY), hubCuts);

    // 2. 3x 03B_Rotor_Concha (45 deg conical cups + horizontal flat-bed arms + L-hooks)
    const cupR = cupD / 2;
    const cupRmm = cupR / millimeter;
    const armRmm = cupArmR / millimeter;
    const cupWall = 1.8;
    const lipH = 4.0;
    const apexR = 4.0;
    const coneH = cupRmm - apexR;
    const cupZ = 66.5 * millimeter; // bottoms 48.5 mm (4.9 clear above dome), tops 84.5 mm (2.0 clear below hatch)
    const cupAxis = line(vector(cupArmR, -2.25 * millimeter, cupZ), vector(0, 1, 0));

    var armBodies = [];
    for (var k = 0; k < 3; k += 1)
    {
        var aId = id + ("arm" ~ k);
        var cupSk = newSketchOnPlane(context, aId + "cupSk", {
            "sketchPlane" : plane(vector(cupArmR, -2.25 * millimeter, cupZ), vector(0, 0, 1), vector(1, 0, 0))
        });
        skPolyline(cupSk, "cupPoly", {
            "points" : [
                vector(cupRmm - cupWall, 0.0) * millimeter,
                vector(cupRmm, 0.0) * millimeter,
                vector(cupRmm, lipH) * millimeter,
                vector(apexR, lipH + coneH) * millimeter,
                vector(0.0, lipH + coneH) * millimeter,
                vector(0.0, lipH + coneH - 2.4) * millimeter,
                vector(apexR - 0.8, lipH + coneH - 2.4) * millimeter,
                vector(cupRmm - cupWall, lipH) * millimeter,
                vector(cupRmm - cupWall, 0.0) * millimeter
            ]
        });
        skSolve(cupSk);
        opRevolve(context, aId + "cupRev", {
            "entities" : qSketchRegion(aId + "cupSk"),
            "axis" : cupAxis,
            "angleForward" : 360 * degree
        });
        opDeleteBodies(context, aId + "delCupSk", {
            "entities" : qCreatedBy(aId + "cupSk", EntityType.BODY)
        });

        var armSk = newSketchOnPlane(context, aId + "armSk", {
            "sketchPlane" : plane(vector(0, -2.25, 0) * millimeter, vector(0, -1, 0), vector(1, 0, 0))
        });
        skPolyline(armSk, "armPoly", {
            "points" : [
                vector(11.8, hubBot + 0.1) * millimeter,
                vector(16.0, hubBot + 0.1) * millimeter,
                vector(armRmm - cupRmm + 1.0, 63.5) * millimeter,
                vector(armRmm - cupRmm + 1.0, 69.5) * millimeter,
                vector(15.2, sockTop - 0.2) * millimeter,
                vector(11.8, sockTop - 0.2) * millimeter,
                vector(11.8, hubBot + 0.1) * millimeter
            ]
        });
        skSolve(armSk);
        opExtrude(context, aId + "armExt", {
            "entities" : qSketchRegion(aId + "armSk"),
            "direction" : vector(0, 1, 0),
            "endBound" : BoundingType.BLIND,
            "endDepth" : 4.0 * millimeter
        });
        opDeleteBodies(context, aId + "delArmSk", {
            "entities" : qCreatedBy(aId + "armSk", EntityType.BODY)
        });

        fCuboid(context, aId + "hook", {
            "corner1" : vector(11.8, -2.25, hubBot + 0.1) * millimeter,
            "corner2" : vector(13.2, 3.95, sockTop - 0.2) * millimeter
        });

        var unitQ = doUnion(context, aId + "unit", [
            qCreatedBy(aId + "cupRev", EntityType.BODY),
            qCreatedBy(aId + "armExt", EntityType.BODY),
            qCreatedBy(aId + "hook", EntityType.BODY)
        ]);
        if (k > 0)
        {
            opTransform(context, aId + "rot", {
                "bodies" : unitQ,
                "transform" : rotationAround(zAxis, (120 * k) * degree)
            });
        }
        armBodies = append(armBodies, unitQ);
    }

    // 3. 03C_Rotor_Anel_Trava (bottom ring securing L-hooks & lower 6800 bearing with 3x M2.5 screws)
    fCylinder(context, id + "ringOut", {
        "bottomCenter" : vector(0, 0, 52.2) * millimeter,
        "topCenter" : vector(0, 0, hubBot - 0.2) * millimeter,
        "radius" : 15.5 * millimeter
    });
    var ringCuts = [];
    fCylinder(context, id + "ringIn", {
        "bottomCenter" : vector(0, 0, 51.8) * millimeter,
        "topCenter" : vector(0, 0, hubBot + 0.2) * millimeter,
        "radius" : 7.5 * millimeter
    });
    ringCuts = append(ringCuts, qCreatedBy(id + "ringIn", EntityType.BODY));
    for (var k = 0; k < 3; k += 1)
    {
        var ang = (60 + 120 * k) * degree;
        fCylinder(context, id + ("ringScrew" ~ k), {
            "bottomCenter" : vector(13.2 * cos(ang), 13.2 * sin(ang), 51.8) * millimeter,
            "topCenter" : vector(13.2 * cos(ang), 13.2 * sin(ang), hubBot + 0.2) * millimeter,
            "radius" : 1.35 * millimeter
        });
        ringCuts = append(ringCuts, qCreatedBy(id + ("ringScrew" ~ k), EntityType.BODY));
    }
    var ringBody = doSubtract(context, id + "ringFinal", qCreatedBy(id + "ringOut", EntityType.BODY), ringCuts);

    // 4. 03D_Espacador_6800 (outer-race spacer tube between Z=61 & Z=75 bearings)
    fCylinder(context, id + "spOut", {
        "bottomCenter" : vector(0, 0, 61.15) * millimeter,
        "topCenter" : vector(0, 0, 74.85) * millimeter,
        "radius" : (brgR - 0.175) * millimeter
    });
    fCylinder(context, id + "spIn", {
        "bottomCenter" : vector(0, 0, 60.8) * millimeter,
        "topCenter" : vector(0, 0, 75.2) * millimeter,
        "radius" : 7.0 * millimeter
    });
    var spacerBody = doSubtract(context, id + "spFinal", qCreatedBy(id + "spOut", EntityType.BODY), [qCreatedBy(id + "spIn", EntityType.BODY)]);

    if (printLayout)
    {
        const xAxis = line(vector(0, 0, 0) * millimeter, vector(1, 0, 0));
        opTransform(context, id + "layHub", {
            "bodies" : hubBody,
            "transform" : transform(vector(95, 0, -hubBot) * millimeter)
        });
        for (var k = 0; k < 3; k += 1)
        {
            opTransform(context, id + ("layArm" ~ k), {
                "bodies" : armBodies[k],
                "transform" : transform(vector(145, -50 + 50 * k, 66.5) * millimeter)
                              * rotationAround(xAxis, -90 * degree)
                              * rotationAround(zAxis, (-120 * k) * degree)
            });
        }
        opTransform(context, id + "layRing", {
            "bodies" : ringBody,
            "transform" : transform(vector(95, 45, -52.2) * millimeter)
        });
        opTransform(context, id + "laySp", {
            "bodies" : spacerBody,
            "transform" : transform(vector(95, -45, -61.15) * millimeter)
        });
    }

    return { "hub" : hubBody, "arms" : armBodies, "ring" : ringBody, "spacer" : spacerBody };
}

/*
 * Part 04: Top 360-deg Unobstructed Modern Aero Wind Vane on 1x 6001 (12x28x8 mm) Bearing
 */
function buildTopBalancedVane(context is Context, id is Id, z0 is ValueWithUnits, magDirD is ValueWithUnits,
                              brg6001OD is ValueWithUnits, noseLen is ValueWithUnits) returns Query
{
    const zVal = z0 / millimeter;
    const noseVal = noseLen / millimeter;
    const brgR = (brg6001OD / millimeter) / 2.0; // 14.075 mm
    const zAxis = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));
    const xAxisCL = line(vector(0, 0, zVal + 9.8) * millimeter, vector(1, 0, 0));

    // A. Domed aerodynamic 6001 bearing hub (coplanar flat bed at Z=z0+4.2 mm for support-free printing)
    var hubSk = newSketchOnPlane(context, id + "vHubSk", {
        "sketchPlane" : plane(vector(0, 0, 0) * millimeter, vector(0, -1, 0), vector(1, 0, 0))
    });
    skPolyline(hubSk, "vHubPoly", {
        "points" : [
            vector(7.5, zVal + 17.6) * millimeter,
            vector(0.0, zVal + 17.6) * millimeter,
            vector(0.0, zVal + 4.20) * millimeter,
            vector(3.5, zVal + 4.20) * millimeter,
            vector(3.5, zVal + 14.0) * millimeter,
            vector(10.5, zVal + 14.0) * millimeter,
            vector(10.5, zVal + 12.6) * millimeter,
            vector(brgR, zVal + 12.6) * millimeter,
            vector(brgR, zVal + 4.2) * millimeter,
            vector(16.4, zVal + 4.2) * millimeter,
            vector(17.0, zVal + 4.8) * millimeter,
            vector(16.6, zVal + 13.2) * millimeter
        ]
    });
    skFitSpline(hubSk, "vHubDome", {
        "points" : [
            vector(16.6, zVal + 13.2) * millimeter,
            vector(15.4, zVal + 15.6) * millimeter,
            vector(12.2, zVal + 17.2) * millimeter,
            vector(7.5, zVal + 17.6) * millimeter
        ]
    });
    skSolve(hubSk);
    opRevolve(context, id + "vHubRev", {
        "entities" : qSketchRegion(id + "vHubSk"),
        "axis" : zAxis,
        "angleForward" : 360 * degree
    });
    opDeleteBodies(context, id + "delVHubSk", {
        "entities" : qCreatedBy(id + "vHubSk", EntityType.BODY)
    });

    // B1. Forward ogive pointer nose (+X, holds M5x12 Inox A4 trim screw) + flat-bottom aero chin keel on Z=z0+4.20 mm
    var noseSk = newSketchOnPlane(context, id + "noseSk", {
        "sketchPlane" : plane(vector(0, 0, zVal + 9.8) * millimeter, vector(0, -1, 0), vector(1, 0, 0))
    });
    skPolyline(noseSk, "noseAxis", {
        "points" : [
            vector(noseVal, 0.0) * millimeter,
            vector(14.5, 0.0) * millimeter,
            vector(14.5, 5.6) * millimeter
        ]
    });
    skFitSpline(noseSk, "noseCurve", {
        "points" : [
            vector(14.5, 5.6) * millimeter,
            vector(14.5 + (noseVal - 18.7) * 0.55, 4.9) * millimeter,
            vector(noseVal - 4.2, 4.2) * millimeter,
            vector(noseVal - 1.5, 3.2) * millimeter,
            vector(noseVal, 0.0) * millimeter
        ]
    });
    skSolve(noseSk);
    opRevolve(context, id + "noseRev", {
        "entities" : qSketchRegion(id + "noseSk"),
        "axis" : xAxisCL,
        "angleForward" : 360 * degree
    });
    opDeleteBodies(context, id + "delNoseSk", {
        "entities" : qCreatedBy(id + "noseSk", EntityType.BODY)
    });

    var keelSk = newSketchOnPlane(context, id + "keelSk", {
        "sketchPlane" : plane(vector(0, 1.5, 0) * millimeter, vector(0, -1, 0), vector(1, 0, 0))
    });
    skPolyline(keelSk, "keelPoly", {
        "points" : [
            vector(14.5, zVal + 4.2) * millimeter,
            vector(noseVal - 4.5, zVal + 4.2) * millimeter,
            vector(noseVal - 1.8, zVal + 8.5) * millimeter,
            vector(14.5, zVal + 9.8) * millimeter,
            vector(14.5, zVal + 4.2) * millimeter
        ]
    });
    skSolve(keelSk);
    opExtrude(context, id + "noseKeel", {
        "entities" : qSketchRegion(id + "keelSk"),
        "direction" : vector(0, -1, 0),
        "endBound" : BoundingType.BLIND,
        "endDepth" : 3.0 * millimeter
    });
    opDeleteBodies(context, id + "delKeelSk", {
        "entities" : qCreatedBy(id + "keelSk", EntityType.BODY)
    });

    // B2. Tapered flat-bottom tail spine (-X loft sitting flat on Z=z0+4.20 mm for support-free printing)
    var tSec1 = newSketchOnPlane(context, id + "tailSec1", {
        "sketchPlane" : plane(vector(-14.5, 0, 0) * millimeter, vector(1, 0, 0), vector(0, 1, 0))
    });
    skPolyline(tSec1, "ts1Poly", {
        "points" : [
            vector(-4.2, zVal + 4.2) * millimeter,
            vector(4.2, zVal + 4.2) * millimeter,
            vector(4.8, zVal + 9.0) * millimeter,
            vector(1.1, zVal + 13.5) * millimeter,
            vector(-1.1, zVal + 13.5) * millimeter,
            vector(-4.8, zVal + 9.0) * millimeter,
            vector(-4.2, zVal + 4.2) * millimeter
        ]
    });
    skSolve(tSec1);

    var tSec2 = newSketchOnPlane(context, id + "tailSec2", {
        "sketchPlane" : plane(vector(-60.0, 0, 0) * millimeter, vector(1, 0, 0), vector(0, 1, 0))
    });
    skPolyline(tSec2, "ts2Poly", {
        "points" : [
            vector(-1.1, zVal + 4.2) * millimeter,
            vector(1.1, zVal + 4.2) * millimeter,
            vector(1.5, zVal + 6.0) * millimeter,
            vector(1.1, zVal + 8.0) * millimeter,
            vector(-1.1, zVal + 8.0) * millimeter,
            vector(-1.5, zVal + 6.0) * millimeter,
            vector(-1.1, zVal + 4.2) * millimeter
        ]
    });
    skSolve(tSec2);

    opLoft(context, id + "tailSpine", {
        "profileSubqueries" : [
            qSketchRegion(id + "tailSec1"),
            qSketchRegion(id + "tailSec2")
        ]
    });
    opDeleteBodies(context, id + "delTSec1", { "entities" : qCreatedBy(id + "tailSec1", EntityType.BODY) });
    opDeleteBodies(context, id + "delTSec2", { "entities" : qCreatedBy(id + "tailSec2", EntityType.BODY) });

    // C. Swept racing shark-fin (-X, brought all the way down flat to Z=z0+4.20 mm bed plane)
    var finSk = newSketchOnPlane(context, id + "finSk", {
        "sketchPlane" : plane(vector(0, 1.1, 0) * millimeter, vector(0, -1, 0), vector(1, 0, 0))
    });
    skFitSpline(finSk, "dorsal", {
        "points" : [
            vector(-10.5, zVal + 16.0) * millimeter,
            vector(-19.0, zVal + 18.2) * millimeter,
            vector(-35.0, zVal + 23.2) * millimeter,
            vector(-51.0, zVal + 27.0) * millimeter,
            vector(-58.5, zVal + 27.8) * millimeter,
            vector(-62.5, zVal + 27.0) * millimeter
        ]
    });
    skFitSpline(finSk, "trailing", {
        "points" : [
            vector(-62.5, zVal + 27.0) * millimeter,
            vector(-60.8, zVal + 18.0) * millimeter,
            vector(-59.5, zVal + 9.0) * millimeter,
            vector(-58.5, zVal + 3.8) * millimeter
        ]
    });
    skPolyline(finSk, "root", {
        "points" : [
            vector(-58.5, zVal + 3.8) * millimeter,
            vector(-15.5, zVal + 3.8) * millimeter,
            vector(-15.5, zVal + 14.5) * millimeter,
            vector(-10.5, zVal + 16.0) * millimeter
        ]
    });
    skSolve(finSk);
    opExtrude(context, id + "finExt", {
        "entities" : qSketchRegion(id + "finSk"),
        "direction" : vector(0, -1, 0),
        "endBound" : BoundingType.BLIND,
        "endDepth" : 2.2 * millimeter
    });
    opDeleteBodies(context, id + "delFinSk", {
        "entities" : qCreatedBy(id + "finSk", EntityType.BODY)
    });
    try silent
    {
        opFillet(context, id + "finFillet", {
            "entities" : qOwnedByBody(qCreatedBy(id + "finExt", EntityType.BODY), EntityType.EDGE),
            "radius" : 0.85 * millimeter
        });
    }
    catch
    {
        try silent
        {
            opFillet(context, id + "finFilletFb", {
                "entities" : qOwnedByBody(qCreatedBy(id + "finExt", EntityType.BODY), EntityType.EDGE),
                "radius" : 0.5 * millimeter
            });
        }
    }

    var solid = doUnion(context, id + "vaneUnion", [
        qCreatedBy(id + "vHubRev", EntityType.BODY),
        qCreatedBy(id + "noseRev", EntityType.BODY),
        qCreatedBy(id + "noseKeel", EntityType.BODY),
        qCreatedBy(id + "tailSpine", EntityType.BODY),
        qCreatedBy(id + "finExt", EntityType.BODY)
    ]);

    var cuts = [];
    // Flat print-bed plane trim across entire vane bottom at Z = z0 + 4.20 mm (1.0 mm clear above 02 roof)
    fCylinder(context, id + "flatBedTrim", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, z0 + 3.4 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, z0 + 4.2 * millimeter),
        "radius" : 75.0 * millimeter
    });
    cuts = append(cuts, qCreatedBy(id + "flatBedTrim", EntityType.BODY));

    // Post-union annular bearing cavity safety cut (guarantees clean bore R=3.55..brgR, Z=z0+4.0..z0+12.6)
    fCylinder(context, id + "brgBoreOut", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, z0 + 4.0 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, z0 + 12.6 * millimeter),
        "radius" : brgR * millimeter
    });
    fCylinder(context, id + "brgBoreIn", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, z0 + 3.8 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, z0 + 12.8 * millimeter),
        "radius" : 3.55 * millimeter
    });
    cuts = append(cuts, doSubtract(context, id + "brgBore",
                                   qCreatedBy(id + "brgBoreOut", EntityType.BODY),
                                   [qCreatedBy(id + "brgBoreIn", EntityType.BODY)]));

    // Annular turret clearance above 6001 (R=3.55..10.5, Z=z0+12.4..z0+14.0 mm)
    fCylinder(context, id + "turClrOut", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, z0 + 12.4 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, z0 + 14.0 * millimeter),
        "radius" : 10.5 * millimeter
    });
    fCylinder(context, id + "turClrIn", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, z0 + 12.2 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, z0 + 14.2 * millimeter),
        "radius" : 3.55 * millimeter
    });
    cuts = append(cuts, doSubtract(context, id + "turClr",
                                   qCreatedBy(id + "turClrOut", EntityType.BODY),
                                   [qCreatedBy(id + "turClrIn", EntityType.BODY)]));

    // Bottom central diametric magnet pocket (Z = z0 + 4.20 .. z0 + 6.85 mm)
    fCylinder(context, id + "magPocket", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, z0 + 3.8 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, z0 + 6.85 * millimeter),
        "radius" : magDirD / 2
    });
    cuts = append(cuts, qCreatedBy(id + "magPocket", EntityType.BODY));

    // 0 deg Bow alignment tick notch on +X edge of magnet pocket
    fCuboid(context, id + "alignTick", {
        "corner1" : vector(2.8, -0.4, zVal + 3.8) * millimeter,
        "corner2" : vector(3.8, 0.4, zVal + 5.35) * millimeter
    });
    cuts = append(cuts, qCreatedBy(id + "alignTick", EntityType.BODY));

    // Counterweight M5x12 trim bolt hole in ogive nose
    fCylinder(context, id + "trimBolt", {
        "bottomCenter" : vector(noseLen - 12.5 * millimeter, 0 * millimeter, z0 + 9.8 * millimeter),
        "topCenter" : vector(noseLen + 1.0 * millimeter, 0 * millimeter, z0 + 9.8 * millimeter),
        "radius" : 2.2 * millimeter
    });
    cuts = append(cuts, qCreatedBy(id + "trimBolt", EntityType.BODY));

    return doSubtract(context, id + "final", solid, cuts);
}

/*
 * Part 05: Lower Regatta Guard Cage (protects 3-cup rotor while leaving top Catavento 100% open)
 */
function buildLowerGuardCage(context is Context, id is Id, z0 is ValueWithUnits,
                             cupArmR is ValueWithUnits, cupD is ValueWithUnits) returns Query
{
    const zVal = z0 / millimeter;
    const cageR = cupArmR + cupD / 2 + 9.0 * millimeter; // 72.0 mm
    const rIn = cageR - 2.0 * millimeter;
    const rOut = cageR + 2.0 * millimeter;
    const zBot = 45.75; // bottom Z=44.0 (0.4 clear of tampa_gps), top Z=47.5 (1.0 clear below cups 48.5)
    const zTop = 86.75; // Z=85.0..88.5 (0.5 above cups 84.5, clear of R<=33.8 mm hatch flange)

    // Collar gripping 01A base collar (R=7.0 mm) + 3 radial spokes at +60, -60, 180 deg
    fCylinder(context, id + "colOut", {
        "bottomCenter" : vector(0, 0, 44.0) * millimeter,
        "topCenter" : vector(0, 0, 47.5) * millimeter,
        "radius" : 10.0 * millimeter
    });
    fCylinder(context, id + "colIn", {
        "bottomCenter" : vector(0, 0, 43.5) * millimeter,
        "topCenter" : vector(0, 0, 48.0) * millimeter,
        "radius" : 7.2 * millimeter
    });
    var collar = doSubtract(context, id + "collar", qCreatedBy(id + "colOut", EntityType.BODY), [qCreatedBy(id + "colIn", EntityType.BODY)]);

    fCylinder(context, id + "botRingOut", {
        "bottomCenter" : vector(0, 0, zBot - 1.75) * millimeter,
        "topCenter" : vector(0, 0, zBot + 1.75) * millimeter,
        "radius" : rOut
    });
    fCylinder(context, id + "botRingIn", {
        "bottomCenter" : vector(0, 0, zBot - 2.5) * millimeter,
        "topCenter" : vector(0, 0, zBot + 2.5) * millimeter,
        "radius" : rIn
    });
    var botRing = doSubtract(context, id + "botRing", qCreatedBy(id + "botRingOut", EntityType.BODY), [qCreatedBy(id + "botRingIn", EntityType.BODY)]);

    fCylinder(context, id + "topRingOut", {
        "bottomCenter" : vector(0, 0, zTop - 1.75) * millimeter,
        "topCenter" : vector(0, 0, zTop + 1.75) * millimeter,
        "radius" : rOut
    });
    fCylinder(context, id + "topRingIn", {
        "bottomCenter" : vector(0, 0, zTop - 2.5) * millimeter,
        "topCenter" : vector(0, 0, zTop + 2.5) * millimeter,
        "radius" : rIn
    });
    var topRing = doSubtract(context, id + "topRing", qCreatedBy(id + "topRingOut", EntityType.BODY), [qCreatedBy(id + "topRingIn", EntityType.BODY)]);

    const zAxis = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));
    var parts = [collar, botRing, topRing];
    for (var i = 0; i < 3; i += 1)
    {
        var angDeg = [60, -60, 180][i];
        var ang = angDeg * degree;
        var sx = cageR * cos(ang);
        var sy = cageR * sin(ang);
        fCylinder(context, id + ("strut" ~ i), {
            "bottomCenter" : vector(sx, sy, zBot * millimeter),
            "topCenter" : vector(sx, sy, zTop * millimeter),
            "radius" : 1.75 * millimeter
        });
        parts = append(parts, qCreatedBy(id + ("strut" ~ i), EntityType.BODY));

        fCuboid(context, id + ("spoke" ~ i), {
            "corner1" : vector(9.5 * millimeter, -2.0 * millimeter, 44.0 * millimeter),
            "corner2" : vector(cageR + 1.0 * millimeter, 2.0 * millimeter, 47.5 * millimeter)
        });
        var spQ = qCreatedBy(id + ("spoke" ~ i), EntityType.BODY);
        opTransform(context, id + ("spRot" ~ i), {
            "bodies" : spQ,
            "transform" : rotationAround(zAxis, ang)
        });
        parts = append(parts, spQ);
    }

    return doUnion(context, id + "final", parts);
}

/*
 * Reference Hardware (PCB upright F.Cu @ z0, GPS patch, magnets, 2x 6800 & 2x 6801 bearings)
 */
function buildReferenceHardware(context is Context, id is Id, z0 is ValueWithUnits)
{
    const zVal = z0 / millimeter;

    // ANEMO_SUB upright: B.Cu at z0 - 1.6, F.Cu at z0, AS5600/DRV5033 on top (+Z)
    fCuboid(context, id + "pcbFR4", {
        "corner1" : vector(-15.2 * millimeter, -4.6 * millimeter, z0 - 1.6 * millimeter),
        "corner2" : vector(10.0 * millimeter, 4.6 * millimeter, z0)
    });
    fCuboid(context, id + "pcbAS5600", {
        "corner1" : vector(-2.45 * millimeter, -2.0 * millimeter, z0 - 0.05 * millimeter),
        "corner2" : vector(2.45 * millimeter, 2.0 * millimeter, z0 + 1.75 * millimeter)
    });
    fCuboid(context, id + "pcbDRV5033", {
        "corner1" : vector(7.25 * millimeter, -1.5 * millimeter, z0 - 0.05 * millimeter),
        "corner2" : vector(8.75 * millimeter, 1.5 * millimeter, z0 + 1.15 * millimeter)
    });
    var pcbRef = doUnion(context, id + "pcbRef", [
        qCreatedBy(id + "pcbFR4", EntityType.BODY),
        qCreatedBy(id + "pcbAS5600", EntityType.BODY),
        qCreatedBy(id + "pcbDRV5033", EntityType.BODY)
    ]);
    nameAndColor(context, pcbRef, "REF_PCB_ANEMO_SUB", color(0.08, 0.45, 0.22));

    fCuboid(context, id + "gpsPatch", {
        "corner1" : vector(8.0, -12.5, 16.0) * millimeter,
        "corner2" : vector(33.0, 12.5, 22.0) * millimeter
    });
    nameAndColor(context, qCreatedBy(id + "gpsPatch", EntityType.BODY), "REF_GPS_Patch_25x25", color(0.18, 0.55, 0.26));

    // Diametric Magnet Ø6 x 2.5 mm inside top Catavento snout (Z = z0 + 4.20 .. z0 + 6.70 mm)
    fCylinder(context, id + "magDir", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, z0 + 4.20 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, z0 + 6.70 * millimeter),
        "radius" : 3.0 * millimeter
    });
    nameAndColor(context, qCreatedBy(id + "magDir", EntityType.BODY), "REF_Magnet_Dir_6x2p5_Diametric", color(0.85, 0.18, 0.18));

    // 2x Axial Speed Magnets Ø4 x 2.0 mm in top of 03A rotor hub
    fCylinder(context, id + "magSpd1", {
        "bottomCenter" : vector(8.0, 0.0, zVal - 6.0) * millimeter,
        "topCenter" : vector(8.0, 0.0, zVal - 4.0) * millimeter,
        "radius" : 2.0 * millimeter
    });
    nameAndColor(context, qCreatedBy(id + "magSpd1", EntityType.BODY), "REF_Magnet_Spd_1", color(0.75, 0.78, 0.82));

    fCylinder(context, id + "magSpd2", {
        "bottomCenter" : vector(-8.0, 0.0, zVal - 6.0) * millimeter,
        "topCenter" : vector(-8.0, 0.0, zVal - 4.0) * millimeter,
        "radius" : 2.0 * millimeter
    });
    nameAndColor(context, qCreatedBy(id + "magSpd2", EntityType.BODY), "REF_Magnet_Spd_2", color(0.75, 0.78, 0.82));

    // 2x 6800 (10x19x5 mm) + 1x 6001 (12x28x8 mm) ZrO2 Ceramic Bearings
    const brgSpecs = [
        [56.0, 61.0, 5.0, 9.5, "REF_Bearing_6800_Bot"],
        [75.0, 80.0, 5.0, 9.5, "REF_Bearing_6800_Top"],
        [zVal + 4.5, zVal + 12.5, 6.0, 14.0, "REF_Bearing_6001"]
    ];
    for (var i = 0; i < size(brgSpecs); i += 1)
    {
        var b = brgSpecs[i];
        fCylinder(context, id + ("bOut" ~ i), {
            "bottomCenter" : vector(0, 0, b[0]) * millimeter,
            "topCenter" : vector(0, 0, b[1]) * millimeter,
            "radius" : b[3] * millimeter
        });
        fCylinder(context, id + ("bIn" ~ i), {
            "bottomCenter" : vector(0, 0, b[0] - 0.5) * millimeter,
            "topCenter" : vector(0, 0, b[1] + 0.5) * millimeter,
            "radius" : b[2] * millimeter
        });
        var brgQ = doSubtract(context, id + ("brg" ~ i),
                              qCreatedBy(id + ("bOut" ~ i), EntityType.BODY),
                              [qCreatedBy(id + ("bIn" ~ i), EntityType.BODY)]);
        nameAndColor(context, brgQ, b[4], color(0.95, 0.95, 0.92));
    }
}
