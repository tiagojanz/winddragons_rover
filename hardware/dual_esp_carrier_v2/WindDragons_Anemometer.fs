FeatureScript 3112;
import(path : "onshape/std/common.fs", version : "3112.0");

/*
 * WindDragons Rover — Contactless Coaxial Magnetic Anemometer (IP68)
 * Parametric FeatureScript Generator paired with Anemometer_SubBoard_3D (ANEMO_SUB).
 *
 * Coordinate Convention (matches Anemometer_SubBoard_3D.step center on AS5600):
 *   Origin (0, 0, 0) : Coaxial spin axis centered on U_WDIR (AS5600) F.Cu pad plane
 *   +X               : Bow (0 deg Proa)
 *   -X               : Stern (180 deg, mast L-neck side)
 *   +Y               : Starboard (+Y waterproof PCB hatch side)
 *   +Z               : Up (Speed rotor, DRV5033 side)
 *   -Z               : Down (Direction vane, AS5600 side)
 */

export const MAG_DIR_BOUNDS = { (millimeter) : [3.0, 6.2, 15.0] } as LengthBoundSpec;
export const MAG_SPD_BOUNDS = { (millimeter) : [2.0, 4.2, 10.0] } as LengthBoundSpec;
export const BRG_OD_BOUNDS  = { (millimeter) : [8.0, 11.15, 25.0] } as LengthBoundSpec;
export const MAST_OD_BOUNDS = { (millimeter) : [10.0, 16.2, 35.0] } as LengthBoundSpec;
export const CUP_D_BOUNDS   = { (millimeter) : [20.0, 36.0, 70.0] } as LengthBoundSpec;
export const ARM_R_BOUNDS   = { (millimeter) : [25.0, 45.0, 110.0] } as LengthBoundSpec;
export const NOSE_L_BOUNDS  = { (millimeter) : [10.0, 19.1, 50.0] } as LengthBoundSpec;

annotation { "Feature Type Name" : "WindDragons Anemometer" }
export const windDragonsAnemometer = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Include Mast Deck Base (01)", "Default" : true }
        definition.includeBase is boolean;

        annotation { "Name" : "Include Regatta Guard Cage (06)", "Default" : true }
        definition.includeGuardCage is boolean;

        annotation { "Name" : "Include Reference Hardware", "Default" : true }
        definition.includeReferenceHardware is boolean;

        annotation { "Name" : "Diametric Magnet Pocket Dia" }
        isLength(definition.magDirD, MAG_DIR_BOUNDS);

        annotation { "Name" : "Speed Magnet Pocket Dia" }
        isLength(definition.magSpdD, MAG_SPD_BOUNDS);

        annotation { "Name" : "Bearing 685 Bore Dia" }
        isLength(definition.bearingOD, BRG_OD_BOUNDS);

        annotation { "Name" : "Mast Tube Socket Dia" }
        isLength(definition.mastOD, MAST_OD_BOUNDS);

        annotation { "Name" : "Cup Outer Dia" }
        isLength(definition.cupD, CUP_D_BOUNDS);

        annotation { "Name" : "Cup Arm Radius" }
        isLength(definition.cupArmR, ARM_R_BOUNDS);

        annotation { "Name" : "Vane Counterweight Nose Length" }
        isLength(definition.noseLen, NOSE_L_BOUNDS);
    }
    {
        const mastX = -72.0 * millimeter;
        const baseZ = -120.0 * millimeter;

        var p1 = qNothing();
        if (definition.includeBase)
        {
            p1 = buildMastDeckBase(context, id + "p01_base", mastX, baseZ, definition.mastOD);
            nameAndColor(context, p1, "01_Base_Mastro_Conves", color(0.92, 0.93, 0.95));
        }

        var p2 = buildCentralPod(context, id + "p02_pod", mastX, definition.mastOD);
        nameAndColor(context, p2, "02_Corpo_Estanque_Central", color(0.95, 0.96, 0.97));

        var p3 = buildWaterproofLid(context, id + "p03_lid");
        nameAndColor(context, p3, "03_Tampa_Estanque_ORing", color(0.86, 0.90, 0.96));

        var p4 = buildCupRotor(context, id + "p04_rotor", definition.magSpdD, definition.bearingOD, definition.cupD, definition.cupArmR);
        nameAndColor(context, p4, "04_Rotor_3_Conchas_Topo", color(0.98, 0.52, 0.14));

        var p5 = buildBalancedVane(context, id + "p05_vane", definition.magDirD, definition.bearingOD, definition.noseLen);
        nameAndColor(context, p5, "05_Catavento_Equilibrado_Base", color(0.14, 0.62, 0.92));

        var p6 = qNothing();
        if (definition.includeGuardCage)
        {
            p6 = buildGuardCage(context, id + "p06_cage", mastX, definition.cupArmR, definition.cupD);
            nameAndColor(context, p6, "06_Gaiola_Guarda_Regata", color(0.92, 0.93, 0.95));
        }

        if (definition.includeReferenceHardware)
        {
            buildReferenceHardware(context, id + "ref_hw", mastX, baseZ);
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

function makeStadium(context is Context, id is Id, xMin is ValueWithUnits, xMax is ValueWithUnits,
                     y0 is ValueWithUnits, y1 is ValueWithUnits,
                     zCenter is ValueWithUnits, halfH is ValueWithUnits) returns Query
{
    var xLeft = xMin + halfH;
    var xRight = xMax - halfH;
    fCuboid(context, id + "box", {
        "corner1" : vector(xLeft, y0, zCenter - halfH),
        "corner2" : vector(xRight, y1, zCenter + halfH)
    });
    fCylinder(context, id + "cL", {
        "bottomCenter" : vector(xLeft, y0, zCenter),
        "topCenter" : vector(xLeft, y1, zCenter),
        "radius" : halfH
    });
    fCylinder(context, id + "cR", {
        "bottomCenter" : vector(xRight, y0, zCenter),
        "topCenter" : vector(xRight, y1, zCenter),
        "radius" : halfH
    });
    return doUnion(context, id + "u", [
        qCreatedBy(id + "box", EntityType.BODY),
        qCreatedBy(id + "cL", EntityType.BODY),
        qCreatedBy(id + "cR", EntityType.BODY)
    ]);
}

/*
 * Part 01: Base_Mastro_Conves (Deck Mount with 0 deg Bow Index)
 */
function buildMastDeckBase(context is Context, id is Id, mastX is ValueWithUnits, baseZ is ValueWithUnits,
                           mastOD is ValueWithUnits) returns Query
{
    const flangeR = 26.0 * millimeter;
    const flangeH = 4.0 * millimeter;
    const collarR = 11.6 * millimeter;
    const collarH = 24.0 * millimeter;

    fCylinder(context, id + "flange", {
        "bottomCenter" : vector(mastX, 0 * millimeter, baseZ),
        "topCenter" : vector(mastX, 0 * millimeter, baseZ + flangeH),
        "radius" : flangeR
    });
    fCylinder(context, id + "collar", {
        "bottomCenter" : vector(mastX, 0 * millimeter, baseZ + flangeH - 0.5 * millimeter),
        "topCenter" : vector(mastX, 0 * millimeter, baseZ + flangeH + collarH),
        "radius" : collarR
    });
    fCuboid(context, id + "ears", {
        "corner1" : vector(mastX - collarR - 7.5 * millimeter, -6.0 * millimeter, baseZ + flangeH),
        "corner2" : vector(mastX - 6.0 * millimeter, 6.0 * millimeter, baseZ + flangeH + collarH)
    });
    fCuboid(context, id + "bowRib", {
        "corner1" : vector(mastX + collarR - 1.0 * millimeter, -2.0 * millimeter, baseZ + flangeH - 0.5 * millimeter),
        "corner2" : vector(mastX + flangeR - 1.5 * millimeter, 2.0 * millimeter, baseZ + flangeH + 2.5 * millimeter)
    });

    var solid = doUnion(context, id + "addShell", [
        qCreatedBy(id + "flange", EntityType.BODY),
        qCreatedBy(id + "collar", EntityType.BODY),
        qCreatedBy(id + "ears", EntityType.BODY),
        qCreatedBy(id + "bowRib", EntityType.BODY)
    ]);

    var cuts = [];
    fCylinder(context, id + "mastBore", {
        "bottomCenter" : vector(mastX, 0 * millimeter, baseZ + flangeH),
        "topCenter" : vector(mastX, 0 * millimeter, baseZ + flangeH + collarH + 1.0 * millimeter),
        "radius" : mastOD / 2
    });
    cuts = append(cuts, qCreatedBy(id + "mastBore", EntityType.BODY));

    fCylinder(context, id + "cableBore", {
        "bottomCenter" : vector(mastX, 0 * millimeter, baseZ - 1.0 * millimeter),
        "topCenter" : vector(mastX, 0 * millimeter, baseZ + flangeH + 2.0 * millimeter),
        "radius" : 4.0 * millimeter
    });
    cuts = append(cuts, qCreatedBy(id + "cableBore", EntityType.BODY));

    fCylinder(context, id + "sealRecess", {
        "bottomCenter" : vector(mastX, 0 * millimeter, baseZ - 0.5 * millimeter),
        "topCenter" : vector(mastX, 0 * millimeter, baseZ + 2.5 * millimeter),
        "radius" : 6.0 * millimeter
    });
    cuts = append(cuts, qCreatedBy(id + "sealRecess", EntityType.BODY));

    fCuboid(context, id + "slit", {
        "corner1" : vector(mastX - collarR - 9.0 * millimeter, -1.0 * millimeter, baseZ + flangeH),
        "corner2" : vector(mastX - 2.0 * millimeter, 1.0 * millimeter, baseZ + flangeH + collarH + 1.0 * millimeter)
    });
    cuts = append(cuts, qCreatedBy(id + "slit", EntityType.BODY));

    fCylinder(context, id + "pinchM3", {
        "bottomCenter" : vector(mastX - collarR - 4.0 * millimeter, -8.0 * millimeter, baseZ + flangeH + collarH / 2),
        "topCenter" : vector(mastX - collarR - 4.0 * millimeter, 8.0 * millimeter, baseZ + flangeH + collarH / 2),
        "radius" : 1.7 * millimeter
    });
    cuts = append(cuts, qCreatedBy(id + "pinchM3", EntityType.BODY));

    fCylinder(context, id + "keyPin", {
        "bottomCenter" : vector(mastX, -collarR - 2.0 * millimeter, baseZ + flangeH + 18.0 * millimeter),
        "topCenter" : vector(mastX, collarR + 2.0 * millimeter, baseZ + flangeH + 18.0 * millimeter),
        "radius" : 1.6 * millimeter
    });
    cuts = append(cuts, qCreatedBy(id + "keyPin", EntityType.BODY));

    const bcdR = 21.0 * millimeter;
    for (var i = 0; i < 4; i += 1)
    {
        var ang = (45 + 90 * i) * degree;
        var hx = mastX + bcdR * cos(ang);
        var hy = bcdR * sin(ang);
        fCylinder(context, id + ("bolt" ~ i), {
            "bottomCenter" : vector(hx, hy, baseZ - 1.0 * millimeter),
            "topCenter" : vector(hx, hy, baseZ + flangeH + 1.0 * millimeter),
            "radius" : 1.7 * millimeter
        });
        cuts = append(cuts, qCreatedBy(id + ("bolt" ~ i), EntityType.BODY));
    }

    return doSubtract(context, id + "final", solid, cuts);
}

/*
 * Part 02: Corpo_Estanque_Central (IP68 Blind-Wall Pod + Hatch + C-Frame Arm)
 */
function buildCentralPod(context is Context, id is Id, mastX is ValueWithUnits, mastOD is ValueWithUnits) returns Query
{
    fCylinder(context, id + "pod", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, -3.2 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, 2.9 * millimeter),
        "radius" : 17.0 * millimeter
    });
    fCylinder(context, id + "topBoss", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, 2.7 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, 7.5 * millimeter),
        "radius" : 3.9 * millimeter
    });
    // +Y Hatch neck kept strictly inside pod Z=[-3.2..+2.9 mm] to clear rotor skirt & vane turret
    fCuboid(context, id + "hatchNeck", {
        "corner1" : vector(-17.5 * millimeter, 0 * millimeter, -3.2 * millimeter),
        "corner2" : vector(12.5 * millimeter, 20.2 * millimeter, 2.9 * millimeter)
    });
    // +Y Waterproof PCB Hatch Flange starting at Y=+20.0 mm (clears R=19.2 mm rotor skirt)
    fCuboid(context, id + "hatchFlange", {
        "corner1" : vector(-24.5 * millimeter, 20.0 * millimeter, -6.5 * millimeter),
        "corner2" : vector(19.5 * millimeter, 24.0 * millimeter, 6.5 * millimeter)
    });
    // Horizontal rear L-neck flushed at Z=+2.90 mm to clear rotor skirt (+3.20 mm)
    fCuboid(context, id + "lNeck", {
        "corner1" : vector(mastX, -7.0 * millimeter, -3.2 * millimeter),
        "corner2" : vector(-8.0 * millimeter, 7.0 * millimeter, 2.9 * millimeter)
    });
    // Lower M3 lug beneath L-neck for guard cage saddle pin (below cable tunnel)
    fCuboid(context, id + "cageLug", {
        "corner1" : vector(-62.0 * millimeter, -7.0 * millimeter, -7.0 * millimeter),
        "corner2" : vector(-50.0 * millimeter, 7.0 * millimeter, -3.0 * millimeter)
    });
    fCylinder(context, id + "mastBoss", {
        "bottomCenter" : vector(mastX, 0 * millimeter, -40.0 * millimeter),
        "topCenter" : vector(mastX, 0 * millimeter, 2.9 * millimeter),
        "radius" : 11.2 * millimeter
    });
    fCuboid(context, id + "cArm", {
        "corner1" : vector(mastX, -6.0 * millimeter, -35.0 * millimeter),
        "corner2" : vector(0 * millimeter, 6.0 * millimeter, -29.0 * millimeter)
    });
    fCylinder(context, id + "botHub", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, -35.0 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, -29.0 * millimeter),
        "radius" : 7.5 * millimeter
    });
    fCylinder(context, id + "botShoulder", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, -29.5 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, -25.0 * millimeter),
        "radius" : 3.9 * millimeter
    });

    var solid = doUnion(context, id + "bodyUnion", [
        qCreatedBy(id + "pod", EntityType.BODY),
        qCreatedBy(id + "topBoss", EntityType.BODY),
        qCreatedBy(id + "hatchNeck", EntityType.BODY),
        qCreatedBy(id + "hatchFlange", EntityType.BODY),
        qCreatedBy(id + "lNeck", EntityType.BODY),
        qCreatedBy(id + "cageLug", EntityType.BODY),
        qCreatedBy(id + "mastBoss", EntityType.BODY),
        qCreatedBy(id + "cArm", EntityType.BODY),
        qCreatedBy(id + "botHub", EntityType.BODY),
        qCreatedBy(id + "botShoulder", EntityType.BODY)
    ]);

    var cuts = [];

    fCuboid(context, id + "pcbSlot", {
        "corner1" : vector(-15.45 * millimeter, -4.85 * millimeter, -2.2 * millimeter),
        "corner2" : vector(10.25 * millimeter, 25.0 * millimeter, 1.8 * millimeter)
    });
    cuts = append(cuts, qCreatedBy(id + "pcbSlot", EntityType.BODY));

    var outerRace = makeStadium(context, id + "orOut", -19.4 * millimeter, 14.2 * millimeter,
                                22.5 * millimeter, 25.0 * millimeter, -0.2 * millimeter, 5.5 * millimeter);
    var innerRace = makeStadium(context, id + "orIn", -16.8 * millimeter, 11.6 * millimeter,
                                22.0 * millimeter, 25.5 * millimeter, -0.2 * millimeter, 2.9 * millimeter);
    var orGroove = doSubtract(context, id + "orGroove", outerRace, [innerRace]);
    cuts = append(cuts, orGroove);

    const lidHoles = [
        vector(-21.5, 0.0, -3.8),
        vector(-21.5, 0.0, 3.6),
        vector(16.5, 0.0, -3.8),
        vector(16.5, 0.0, 3.6)
    ];
    for (var i = 0; i < 4; i += 1)
    {
        var p = lidHoles[i];
        fCylinder(context, id + ("lidM3_" ~ i), {
            "bottomCenter" : vector(p[0], 19.5, p[2]) * millimeter,
            "topCenter" : vector(p[0], 25.0, p[2]) * millimeter,
            "radius" : 1.7 * millimeter
        });
        cuts = append(cuts, qCreatedBy(id + ("lidM3_" ~ i), EntityType.BODY));
    }

    fCylinder(context, id + "wireTunnelX", {
        "bottomCenter" : vector(-15.0 * millimeter, 0 * millimeter, -0.2 * millimeter),
        "topCenter" : vector(mastX, 0 * millimeter, -0.2 * millimeter),
        "radius" : 2.5 * millimeter
    });
    cuts = append(cuts, qCreatedBy(id + "wireTunnelX", EntityType.BODY));

    fCylinder(context, id + "wireElbowZ", {
        "bottomCenter" : vector(mastX, 0 * millimeter, -13.0 * millimeter),
        "topCenter" : vector(mastX, 0 * millimeter, 1.5 * millimeter),
        "radius" : 3.0 * millimeter
    });
    cuts = append(cuts, qCreatedBy(id + "wireElbowZ", EntityType.BODY));

    fCylinder(context, id + "mastSocket", {
        "bottomCenter" : vector(mastX, 0 * millimeter, -41.0 * millimeter),
        "topCenter" : vector(mastX, 0 * millimeter, -12.0 * millimeter),
        "radius" : mastOD / 2
    });
    cuts = append(cuts, qCreatedBy(id + "mastSocket", EntityType.BODY));

    fCylinder(context, id + "mastLockM3", {
        "bottomCenter" : vector(mastX, -12.5 * millimeter, -20.0 * millimeter),
        "topCenter" : vector(mastX, 12.5 * millimeter, -20.0 * millimeter),
        "radius" : 1.6 * millimeter
    });
    cuts = append(cuts, qCreatedBy(id + "mastLockM3", EntityType.BODY));

    fCylinder(context, id + "topM5Tap", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, 3.3 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, 8.0 * millimeter),
        "radius" : 2.2 * millimeter
    });
    cuts = append(cuts, qCreatedBy(id + "topM5Tap", EntityType.BODY));

    fCylinder(context, id + "botM5Thru", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, -36.0 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, -24.5 * millimeter),
        "radius" : 2.6 * millimeter
    });
    cuts = append(cuts, qCreatedBy(id + "botM5Thru", EntityType.BODY));

    fCylinder(context, id + "botM5Csk", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, -36.0 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, -31.5 * millimeter),
        "radius" : 4.5 * millimeter
    });
    cuts = append(cuts, qCreatedBy(id + "botM5Csk", EntityType.BODY));

    fCylinder(context, id + "cageNeckM3", {
        "bottomCenter" : vector(-56.0 * millimeter, -8.5 * millimeter, -5.0 * millimeter),
        "topCenter" : vector(-56.0 * millimeter, 8.5 * millimeter, -5.0 * millimeter),
        "radius" : 1.35 * millimeter
    });
    cuts = append(cuts, qCreatedBy(id + "cageNeckM3", EntityType.BODY));

    return doSubtract(context, id + "final", solid, cuts);
}

/*
 * Part 03: Tampa_Estanque_ORing (Waterproof Hatch Cover + PCB Centering Tongue)
 */
function buildWaterproofLid(context is Context, id is Id) returns Query
{
    fCuboid(context, id + "plate", {
        "corner1" : vector(-24.5 * millimeter, 24.05 * millimeter, -6.5 * millimeter),
        "corner2" : vector(19.5 * millimeter, 27.55 * millimeter, 6.5 * millimeter)
    });
    fCuboid(context, id + "tongue", {
        "corner1" : vector(-15.1 * millimeter, 4.95 * millimeter, -1.9 * millimeter),
        "corner2" : vector(9.9 * millimeter, 24.15 * millimeter, 1.5 * millimeter)
    });
    var solid = doUnion(context, id + "join", [
        qCreatedBy(id + "plate", EntityType.BODY),
        qCreatedBy(id + "tongue", EntityType.BODY)
    ]);

    const lidHoles = [
        vector(-21.5, 0.0, -3.8),
        vector(-21.5, 0.0, 3.6),
        vector(16.5, 0.0, -3.8),
        vector(16.5, 0.0, 3.6)
    ];
    var cuts = [];
    for (var i = 0; i < 4; i += 1)
    {
        var p = lidHoles[i];
        fCylinder(context, id + ("clr_" ~ i), {
            "bottomCenter" : vector(p[0], 23.5, p[2]) * millimeter,
            "topCenter" : vector(p[0], 28.0, p[2]) * millimeter,
            "radius" : 1.7 * millimeter
        });
        cuts = append(cuts, qCreatedBy(id + ("clr_" ~ i), EntityType.BODY));
    }

    return doSubtract(context, id + "final", solid, cuts);
}

/*
 * Part 04: Rotor_3_Conchas_Topo (3-Cup Speed Rotor with 2x Axial Magnet Pockets)
 */
function buildCupRotor(context is Context, id is Id, magSpdD is ValueWithUnits, bearingOD is ValueWithUnits,
                       cupD is ValueWithUnits, cupArmR is ValueWithUnits) returns Query
{
    const cupR = cupD / 2;
    const cupWall = 1.6 * millimeter;
    const cupInR = cupR - cupWall;
    const cupZ = 30.0 * millimeter;

    fCylinder(context, id + "disc", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, 3.5 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, 7.2 * millimeter),
        "radius" : 12.0 * millimeter
    });
    fCylinder(context, id + "turret", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, 7.0 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, 22.0 * millimeter),
        "radius" : 9.0 * millimeter
    });

    fCylinder(context, id + "skirtOut", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, 3.2 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, 7.5 * millimeter),
        "radius" : 19.2 * millimeter
    });
    fCylinder(context, id + "skirtIn", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, 2.5 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, 6.2 * millimeter),
        "radius" : 17.7 * millimeter
    });
    var skirt = doSubtract(context, id + "skirt",
                           qCreatedBy(id + "skirtOut", EntityType.BODY),
                           [qCreatedBy(id + "skirtIn", EntityType.BODY)]);

    fCylinder(context, id + "skirtBridge", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, 5.8 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, 7.5 * millimeter),
        "radius" : 19.2 * millimeter
    });

    // Build 3 arms + hemispherical cups cleanly
    const zAxis = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));
    var armParts = [];
    for (var k = 0; k < 3; k += 1)
    {
        var armId = id + ("arm" ~ k);
        fCuboid(context, armId + "beam", {
            "corner1" : vector(7.0 * millimeter, -2.25 * millimeter, 17.0 * millimeter),
            "corner2" : vector(cupArmR - cupInR + 2.0 * millimeter, 2.25 * millimeter, 22.0 * millimeter)
        });
        fCuboid(context, armId + "riser", {
            "corner1" : vector(cupArmR - cupInR - 2.0 * millimeter, -2.25 * millimeter, 17.0 * millimeter),
            "corner2" : vector(cupArmR - cupInR + 2.5 * millimeter, 2.25 * millimeter, cupZ + 2.0 * millimeter)
        });
        opSphere(context, armId + "spOut", {
            "center" : vector(cupArmR, 0 * millimeter, cupZ),
            "radius" : cupR
        });
        opSphere(context, armId + "spIn", {
            "center" : vector(cupArmR, 0 * millimeter, cupZ),
            "radius" : cupInR
        });
        fCuboid(context, armId + "halfCut", {
            "corner1" : vector(cupArmR - cupR - 2.0 * millimeter, -cupR - 2.0 * millimeter, cupZ - cupR - 2.0 * millimeter),
            "corner2" : vector(cupArmR + cupR + 2.0 * millimeter, 0 * millimeter, cupZ + cupR + 2.0 * millimeter)
        });
        var cupQ = doSubtract(context, armId + "cup",
                              qCreatedBy(armId + "spOut", EntityType.BODY),
                              [qCreatedBy(armId + "spIn", EntityType.BODY),
                               qCreatedBy(armId + "halfCut", EntityType.BODY)]);
        var armQ = doUnion(context, armId + "unit", [
            qCreatedBy(armId + "beam", EntityType.BODY),
            qCreatedBy(armId + "riser", EntityType.BODY),
            cupQ
        ]);
        if (k > 0)
        {
            opTransform(context, armId + "rot", {
                "bodies" : armQ,
                "transform" : rotationAround(zAxis, (120 * k) * degree)
            });
        }
        armParts = append(armParts, armQ);
    }

    var solid = doUnion(context, id + "hubUnion", concatenateArrays([
        [
            qCreatedBy(id + "disc", EntityType.BODY),
            qCreatedBy(id + "turret", EntityType.BODY),
            skirt,
            qCreatedBy(id + "skirtBridge", EntityType.BODY)
        ],
        armParts
    ]));

    var cuts = [];
    for (var side in [-8.0, 8.0])
    {
        var tag = side > 0 ? "magP" : "magM";
        fCylinder(context, id + tag, {
            "bottomCenter" : vector(side * millimeter, 0 * millimeter, 3.0 * millimeter),
            "topCenter" : vector(side * millimeter, 0 * millimeter, 5.65 * millimeter),
            "radius" : magSpdD / 2
        });
        cuts = append(cuts, qCreatedBy(id + tag, EntityType.BODY));
    }

    fCylinder(context, id + "innerBore", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, 3.0 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, 23.0 * millimeter),
        "radius" : 4.25 * millimeter
    });
    cuts = append(cuts, qCreatedBy(id + "innerBore", EntityType.BODY));

    fCylinder(context, id + "brgSeatBot", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, 7.5 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, 12.5 * millimeter),
        "radius" : bearingOD / 2
    });
    cuts = append(cuts, qCreatedBy(id + "brgSeatBot", EntityType.BODY));

    fCylinder(context, id + "brgSeatTop", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, 14.0 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, 19.6 * millimeter),
        "radius" : bearingOD / 2
    });
    cuts = append(cuts, qCreatedBy(id + "brgSeatTop", EntityType.BODY));

    return doSubtract(context, id + "final", solid, cuts);
}

/*
 * Part 05: Catavento_Equilibrado_Base (Balanced Vane with Central Ø6x2.5mm Diametric Magnet)
 */
function buildBalancedVane(context is Context, id is Id, magDirD is ValueWithUnits,
                           bearingOD is ValueWithUnits, noseLen is ValueWithUnits) returns Query
{
    fCylinder(context, id + "brgHub", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, -24.5 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, -12.5 * millimeter),
        "radius" : 8.0 * millimeter
    });
    fCylinder(context, id + "magTurret", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, -13.0 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, -3.7 * millimeter),
        "radius" : 5.5 * millimeter
    });
    fCuboid(context, id + "boom", {
        "corner1" : vector(-24.0 * millimeter, -2.25 * millimeter, -18.5 * millimeter),
        "corner2" : vector(4.0 * millimeter, 2.25 * millimeter, -12.5 * millimeter)
    });

    // Plane normal -Y with xAxis +X gives yAxis = (-Y) x (+X) = +Z (so sketch Y == world Z)
    var finSk = newSketchOnPlane(context, id + "finSk", {
        "sketchPlane" : plane(vector(0 * millimeter, 1.1 * millimeter, 0 * millimeter), vector(0, -1, 0), vector(1, 0, 0))
    });
    skPolyline(finSk, "finPoly", {
        "points" : [
            vector(-18.0, -20.5) * millimeter,
            vector(-54.0, -24.5) * millimeter,
            vector(-54.0, -9.0) * millimeter,
            vector(-26.0, -9.0) * millimeter,
            vector(-18.0, -12.5) * millimeter,
            vector(-18.0, -20.5) * millimeter
        ]
    });
    skSolve(finSk);
    opExtrude(context, id + "finExt", {
        "entities" : qSketchRegion(id + "finSk"),
        "direction" : vector(0, -1, 0),
        "endBound" : BoundingType.BLIND,
        "endDepth" : 2.2 * millimeter
    });

    fCylinder(context, id + "noseCyl", {
        "bottomCenter" : vector(2.0 * millimeter, 0 * millimeter, -15.5 * millimeter),
        "topCenter" : vector(noseLen - 5.5 * millimeter, 0 * millimeter, -15.5 * millimeter),
        "radius" : 5.5 * millimeter
    });
    opSphere(context, id + "noseTip", {
        "center" : vector(noseLen - 5.5 * millimeter, 0 * millimeter, -15.5 * millimeter),
        "radius" : 5.5 * millimeter
    });

    var solid = doUnion(context, id + "vaneUnion", [
        qCreatedBy(id + "brgHub", EntityType.BODY),
        qCreatedBy(id + "magTurret", EntityType.BODY),
        qCreatedBy(id + "boom", EntityType.BODY),
        qCreatedBy(id + "finExt", EntityType.BODY),
        qCreatedBy(id + "noseCyl", EntityType.BODY),
        qCreatedBy(id + "noseTip", EntityType.BODY)
    ]);

    var cuts = [];
    fCylinder(context, id + "magPocket", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, -6.35 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, -3.2 * millimeter),
        "radius" : magDirD / 2
    });
    cuts = append(cuts, qCreatedBy(id + "magPocket", EntityType.BODY));

    fCuboid(context, id + "alignTick", {
        "corner1" : vector(2.8 * millimeter, -0.4 * millimeter, -4.6 * millimeter),
        "corner2" : vector(6.0 * millimeter, 0.4 * millimeter, -3.2 * millimeter)
    });
    cuts = append(cuts, qCreatedBy(id + "alignTick", EntityType.BODY));

    fCylinder(context, id + "brgBot", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, -25.0 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, -19.5 * millimeter),
        "radius" : bearingOD / 2
    });
    cuts = append(cuts, qCreatedBy(id + "brgBot", EntityType.BODY));

    fCylinder(context, id + "brgTop", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, -18.0 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, -12.5 * millimeter),
        "radius" : bearingOD / 2
    });
    cuts = append(cuts, qCreatedBy(id + "brgTop", EntityType.BODY));

    fCylinder(context, id + "spacerBore", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, -25.0 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, -12.0 * millimeter),
        "radius" : 4.25 * millimeter
    });
    cuts = append(cuts, qCreatedBy(id + "spacerBore", EntityType.BODY));

    fCylinder(context, id + "trimBolt", {
        "bottomCenter" : vector(noseLen - 12.0 * millimeter, 0 * millimeter, -15.5 * millimeter),
        "topCenter" : vector(noseLen + 1.0 * millimeter, 0 * millimeter, -15.5 * millimeter),
        "radius" : 2.2 * millimeter
    });
    cuts = append(cuts, qCreatedBy(id + "trimBolt", EntityType.BODY));

    return doSubtract(context, id + "final", solid, cuts);
}

/*
 * Part 06: Gaiola_Guarda_Regata (3-Strut Protective Cage with Open Bow)
 */
function buildGuardCage(context is Context, id is Id, mastX is ValueWithUnits,
                        cupArmR is ValueWithUnits, cupD is ValueWithUnits) returns Query
{
    const cageR = cupArmR + cupD / 2 + 9.0 * millimeter; // 72.0 mm
    const rIn = cageR - 2.0 * millimeter;
    const rOut = cageR + 2.0 * millimeter;
    const zBot = 8.5 * millimeter;
    const zTop = 56.0 * millimeter;

    fCylinder(context, id + "botRingOut", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zBot - 1.5 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, zBot + 2.0 * millimeter),
        "radius" : rOut
    });
    fCylinder(context, id + "botRingIn", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zBot - 2.0 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, zBot + 2.5 * millimeter),
        "radius" : rIn
    });
    var botRing = doSubtract(context, id + "botRing",
                             qCreatedBy(id + "botRingOut", EntityType.BODY),
                             [qCreatedBy(id + "botRingIn", EntityType.BODY)]);

    fCylinder(context, id + "topRingOut", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zTop - 1.75 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, zTop + 1.75 * millimeter),
        "radius" : rOut
    });
    fCylinder(context, id + "topRingIn", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zTop - 2.5 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, zTop + 2.5 * millimeter),
        "radius" : rIn
    });
    var topRing = doSubtract(context, id + "topRing",
                             qCreatedBy(id + "topRingOut", EntityType.BODY),
                             [qCreatedBy(id + "topRingIn", EntityType.BODY)]);

    var strutBodies = [];
    for (var i = 0; i < 3; i += 1)
    {
        var ang = [60, -60, 180][i] * degree;
        var sx = cageR * cos(ang);
        var sy = cageR * sin(ang);
        fCylinder(context, id + ("strut" ~ i), {
            "bottomCenter" : vector(sx, sy, zBot),
            "topCenter" : vector(sx, sy, zTop),
            "radius" : 1.75 * millimeter
        });
        strutBodies = append(strutBodies, qCreatedBy(id + ("strut" ~ i), EntityType.BODY));
    }

    fCuboid(context, id + "mountBridge", {
        "corner1" : vector(mastX - 1.0 * millimeter, -4.0 * millimeter, 3.2 * millimeter),
        "corner2" : vector(-49.0 * millimeter, 4.0 * millimeter, zBot + 2.0 * millimeter)
    });
    fCuboid(context, id + "saddle", {
        "corner1" : vector(-63.0 * millimeter, -10.5 * millimeter, -7.0 * millimeter),
        "corner2" : vector(-49.0 * millimeter, 10.5 * millimeter, 6.8 * millimeter)
    });
    fCuboid(context, id + "saddleCut", {
        "corner1" : vector(-64.0 * millimeter, -7.25 * millimeter, -7.5 * millimeter),
        "corner2" : vector(-48.0 * millimeter, 7.25 * millimeter, 3.15 * millimeter)
    });
    var saddleFinal = doSubtract(context, id + "saddleFinal",
                                 qCreatedBy(id + "saddle", EntityType.BODY),
                                 [qCreatedBy(id + "saddleCut", EntityType.BODY)]);
    fCylinder(context, id + "saddlePinCut", {
        "bottomCenter" : vector(-56.0 * millimeter, -11.5 * millimeter, -5.0 * millimeter),
        "topCenter" : vector(-56.0 * millimeter, 11.5 * millimeter, -5.0 * millimeter),
        "radius" : 1.7 * millimeter
    });
    var saddleDrilled = doSubtract(context, id + "saddleDrilled",
                                   saddleFinal,
                                   [qCreatedBy(id + "saddlePinCut", EntityType.BODY)]);

    return doUnion(context, id + "final", concatenateArrays([
        [botRing, topRing, qCreatedBy(id + "mountBridge", EntityType.BODY), saddleDrilled],
        strutBodies
    ]));
}

/*
 * Reference Hardware (non-printable fit-check parts: PCB, magnets, 685 bearings, mast tube)
 */
function buildReferenceHardware(context is Context, id is Id, mastX is ValueWithUnits, baseZ is ValueWithUnits)
{
    fCuboid(context, id + "pcbFR4", {
        "corner1" : vector(-15.2 * millimeter, -4.6 * millimeter, 0.0 * millimeter),
        "corner2" : vector(10.0 * millimeter, 4.6 * millimeter, 1.6 * millimeter)
    });
    fCuboid(context, id + "pcbAS5600", {
        "corner1" : vector(-2.45 * millimeter, -2.0 * millimeter, -1.75 * millimeter),
        "corner2" : vector(2.45 * millimeter, 2.0 * millimeter, 0.05 * millimeter)
    });
    fCuboid(context, id + "pcbDRV5033", {
        "corner1" : vector(7.25 * millimeter, -1.5 * millimeter, -1.15 * millimeter),
        "corner2" : vector(8.75 * millimeter, 1.5 * millimeter, 0.05 * millimeter)
    });
    var pcbRef = doUnion(context, id + "pcbRef", [
        qCreatedBy(id + "pcbFR4", EntityType.BODY),
        qCreatedBy(id + "pcbAS5600", EntityType.BODY),
        qCreatedBy(id + "pcbDRV5033", EntityType.BODY)
    ]);
    nameAndColor(context, pcbRef, "REF_PCB_ANEMO_SUB", color(0.08, 0.45, 0.22));

    fCylinder(context, id + "magDir", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, -6.2 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, -3.7 * millimeter),
        "radius" : 3.0 * millimeter
    });
    nameAndColor(context, qCreatedBy(id + "magDir", EntityType.BODY), "REF_Magnet_Dir_6x2p5_Diametric", color(0.85, 0.18, 0.18));

    fCylinder(context, id + "magSpd1", {
        "bottomCenter" : vector(8.0 * millimeter, 0 * millimeter, 3.5 * millimeter),
        "topCenter" : vector(8.0 * millimeter, 0 * millimeter, 5.5 * millimeter),
        "radius" : 2.0 * millimeter
    });
    nameAndColor(context, qCreatedBy(id + "magSpd1", EntityType.BODY), "REF_Magnet_Spd_1", color(0.75, 0.78, 0.82));

    fCylinder(context, id + "magSpd2", {
        "bottomCenter" : vector(-8.0 * millimeter, 0 * millimeter, 3.5 * millimeter),
        "topCenter" : vector(-8.0 * millimeter, 0 * millimeter, 5.5 * millimeter),
        "radius" : 2.0 * millimeter
    });
    nameAndColor(context, qCreatedBy(id + "magSpd2", EntityType.BODY), "REF_Magnet_Spd_2", color(0.75, 0.78, 0.82));

    const brgZs = [
        [7.5, 12.5, "REF_Bearing_685_Top1"],
        [14.0, 19.0, "REF_Bearing_685_Top2"],
        [-24.5, -19.5, "REF_Bearing_685_Bot1"],
        [-18.0, -13.0, "REF_Bearing_685_Bot2"]
    ];
    for (var i = 0; i < 4; i += 1)
    {
        var b = brgZs[i];
        fCylinder(context, id + ("bOut" ~ i), {
            "bottomCenter" : vector(0, 0, b[0]) * millimeter,
            "topCenter" : vector(0, 0, b[1]) * millimeter,
            "radius" : 5.5 * millimeter
        });
        fCylinder(context, id + ("bIn" ~ i), {
            "bottomCenter" : vector(0, 0, b[0] - 0.5) * millimeter,
            "topCenter" : vector(0, 0, b[1] + 0.5) * millimeter,
            "radius" : 2.5 * millimeter
        });
        var brgQ = doSubtract(context, id + ("brg" ~ i),
                              qCreatedBy(id + ("bOut" ~ i), EntityType.BODY),
                              [qCreatedBy(id + ("bIn" ~ i), EntityType.BODY)]);
        nameAndColor(context, brgQ, b[2], color(0.95, 0.95, 0.92));
    }

    fCylinder(context, id + "mastOut", {
        "bottomCenter" : vector(mastX, 0 * millimeter, baseZ + 4.0 * millimeter),
        "topCenter" : vector(mastX, 0 * millimeter, -12.0 * millimeter),
        "radius" : 8.0 * millimeter
    });
    fCylinder(context, id + "mastIn", {
        "bottomCenter" : vector(mastX, 0 * millimeter, baseZ + 3.5 * millimeter),
        "topCenter" : vector(mastX, 0 * millimeter, -11.5 * millimeter),
        "radius" : 7.0 * millimeter
    });
    var mastTube = doSubtract(context, id + "mastTube",
                              qCreatedBy(id + "mastOut", EntityType.BODY),
                              [qCreatedBy(id + "mastIn", EntityType.BODY)]);
    nameAndColor(context, mastTube, "REF_Mast_Tube_16mm", color(0.18, 0.20, 0.22));
}
