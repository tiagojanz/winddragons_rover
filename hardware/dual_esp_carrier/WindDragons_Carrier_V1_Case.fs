FeatureScript 3112;
import(path : "onshape/std/common.fs", version : "3112.0");

/*
 * WindDragons Rover — Parametric 2-Piece Enclosure for Dual_ESP_Carrier 1 (V1)
 *
 * Coordinate Convention (matches live Onshape Assembly "Dual_ESP_Carrier 1"):
 *   Bare PCB : X = [0.00, 100.00] mm, Y = [-100.00, 0.00] mm, Z = [0.00, 1.51] mm
 *   M3 Holes : H1=(4.5, -4.5), H2=(95.5, -4.5), H3=(4.5, -95.5), H4=(95.5, -95.5)
 *   -Z Side  : Front Control Face (Waveshare LCD, RKJXV Joystick, Servo Pins, DevKitC-1, LoRa)
 *   +Z Side  : Rear Base Tray (Quectel LC29H GPS, SW1..SW4, Rear Headers)
 *
 * Printable Parts Produced:
 *   01_Base_Traseira : Rear enclosure tray (+Z, deeper 32 mm default cavity for 2S battery under PCB),
 *                      4x M3 standoffs with recessed counterbore sleeves, stepped lip groove,
 *                      +X side slot, guide rails, latch pockets & ejector post for 2S battery drawer
 *   02_Tampa_Frente  : Front control lid (-Z), LCD window, step-wall USB-C slot, Joystick hole,
 *                      Servo/Power pin cutouts, 2x D-flat SMA antenna holes (-Z top),
 *                      ESP32-C6-DevKitC-1 dual USB-C wall opening (-Y edge),
 *                      & top micro slide switch slot with interior heat-stake pins
 *   03_Tampa_Servos  : Snap-in cover for Servo recess (-X open for cable exit)
 *   04_Placa_Joystick: Thin finishing plate for Joystick recess surface
 *   05_Gaveta_Bateria: Spring-loaded +X side drawer for 72x34x19 mm 2S LiPo (compliant rear ejector
 *                      spring + dual side snap-latch release arms, 0% support printable)
 */

export const WALL_BOUNDS     = { (millimeter) : [2.0, 2.8, 5.0] } as LengthBoundSpec;
export const CLEAR_BOUNDS    = { (millimeter) : [0.3, 1.0, 3.0] } as LengthBoundSpec;
export const JOY_DIA_BOUNDS  = { (millimeter) : [16.0, 24.8, 32.0] } as LengthBoundSpec;
export const SMA_DIA_BOUNDS  = { (millimeter) : [5.0, 6.5, 10.0] } as LengthBoundSpec;
export const SMA_FLAT_BOUNDS = { (millimeter) : [4.5, 5.8, 9.5] } as LengthBoundSpec;
export const BOSS_BORE_BOUNDS = { (millimeter) : [2.5, 2.9, 4.5] } as LengthBoundSpec;
export const BACK_DEPTH_BOUNDS = { (millimeter) : [21.0, 42.0, 55.0] } as LengthBoundSpec;
export const SCREW_LEN_BOUNDS  = { (millimeter) : [8.0, 12.0, 35.0] } as LengthBoundSpec;
export const DRAWER_OPEN_BOUNDS = { (millimeter) : [0.0, 0.0, 80.0] } as LengthBoundSpec;

annotation { "Feature Type Name" : "WindDragons Carrier V1 Case" }
export const windDragonsCarrierV1Case = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Shell Wall Thickness" }
        isLength(definition.wall, WALL_BOUNDS);

        annotation { "Name" : "PCB XY Clearance" }
        isLength(definition.pcbClear, CLEAR_BOUNDS);

        annotation { "Name" : "Joystick Cutout Diameter" }
        isLength(definition.joyHoleDia, JOY_DIA_BOUNDS);

        annotation { "Name" : "SMA Bulkhead Hole Diameter" }
        isLength(definition.smaDia, SMA_DIA_BOUNDS);

        annotation { "Name" : "SMA D-Hole Flat Width" }
        isLength(definition.smaFlat, SMA_FLAT_BOUNDS);

        annotation { "Name" : "Front Lid M3 Boss Pilot Bore" }
        isLength(definition.m3BossBore, BOSS_BORE_BOUNDS);

        annotation { "Name" : "Rear Tray Depth (2S Battery Space)" }
        isLength(definition.backDepth, BACK_DEPTH_BOUNDS);

        annotation { "Name" : "M3 Closing Screw Length" }
        isLength(definition.m3ScrewLen, SCREW_LEN_BOUNDS);

        annotation { "Name" : "Include Servo Power Header Cutout (J_PWR_SRV)", "Default" : true }
        definition.includePwrCutouts is boolean;

        annotation { "Name" : "Include Side Spring Battery Drawer", "Default" : true }
        definition.includeBatteryDrawer is boolean;

        annotation { "Name" : "Battery Drawer Open Preview Offset" }
        isLength(definition.drawerOpenOffset, DRAWER_OPEN_BOUNDS);

        annotation { "Name" : "Include Reference PCB Block", "Default" : false }
        definition.includeReferencePcb is boolean;
    }
    {
        const wall = definition.wall;
        const clr = definition.pcbClear;

        const xInMin = -clr;
        const xInMax = 100.0 * millimeter + clr;
        const yInMin = -100.0 * millimeter - clr;
        const yInMax = clr;

        const xOutMin = xInMin - wall;
        const xOutMax = xInMax + wall;
        const yOutMin = yInMin - wall;
        const yOutMax = yInMax + wall;

        const rIn = 2.0 * millimeter;
        const rOut = 4.5 * millimeter;

        const lipH = 2.0 * millimeter;
        const stepT = 1.3 * millimeter;
        const lipClear = 0.20 * millimeter;

        const zBackOuter = definition.backDepth;
        const zBackFloor = zBackOuter - wall; // 29.2 mm at default 32 mm (27.6 mm clear under PCB for 2S battery)
        const zPcbRest = 1.60 * millimeter;   // PCB +Z top face

        const zFrontOuter = -18.0 * millimeter;
        const zFrontCeil = -15.4 * millimeter; // 2.6 mm wall; clears LCD at -15.04 mm

        const holes = [
            vector(4.5 * millimeter, -4.5 * millimeter, 0 * millimeter),
            vector(95.5 * millimeter, -4.5 * millimeter, 0 * millimeter),
            vector(4.5 * millimeter, -95.5 * millimeter, 0 * millimeter),
            vector(95.5 * millimeter, -95.5 * millimeter, 0 * millimeter)
        ];

        // 1. Rear Tray (01_Base_Traseira)
        var backTray = buildBackTray(context, id + "back",
            xInMin, xInMax, yInMin, yInMax,
            xOutMin, xOutMax, yOutMin, yOutMax,
            rIn, rOut, lipH, stepT, lipClear,
            zBackFloor, zBackOuter, zPcbRest, holes,
            definition.m3ScrewLen, definition.includeBatteryDrawer);
        nameAndColor(context, backTray, "01_Base_Traseira", color(0.88, 0.90, 0.93));

        // 2. Front Control Lid (02_Tampa_Frente)
        var frontLid = buildFrontLid(context, id + "front",
            xInMin, xInMax, yInMin, yInMax,
            xOutMin, xOutMax, yOutMin, yOutMax,
            rIn, rOut, lipH, stepT,
            zFrontOuter, zFrontCeil, holes,
            definition.joyHoleDia, definition.smaDia, definition.smaFlat,
            definition.m3BossBore, definition.includePwrCutouts);
        nameAndColor(context, frontLid, "02_Tampa_Frente", color(0.22, 0.25, 0.29));

        // 3. Servo Recess Cover (03_Tampa_Servos, open on -X left side for cable exit)
        var servoCover = buildServoCover(context, id + "srvCov",
            xOutMin, 31.0 * millimeter, -89.5 * millimeter, -62.5 * millimeter,
            zFrontOuter, -6.0 * millimeter);
        nameAndColor(context, servoCover, "03_Tampa_Servos", color(0.22, 0.25, 0.29));

        // 4. Joystick Recess Thin Finishing Plate (04_Placa_Joystick)
        var joyPlate = buildJoystickPlate(context, id + "joyPlt",
            63.0 * millimeter, xOutMax, -65.2 * millimeter, -36.8 * millimeter,
            -12.5 * millimeter, definition.joyHoleDia);
        nameAndColor(context, joyPlate, "04_Placa_Joystick", color(0.22, 0.25, 0.29));

        // 5. Spring-Loaded Side Battery Drawer (05_Gaveta_Bateria)
        if (definition.includeBatteryDrawer)
        {
            var batDrawer = buildBatteryDrawer(context, id + "batDrw",
                xInMax, xOutMax, zBackFloor, definition.drawerOpenOffset);
            nameAndColor(context, batDrawer, "05_Gaveta_Bateria", color(0.18, 0.52, 0.85));
        }

        // 6. Optional Reference PCB & 2S 2200mAh LiPo fit-check slabs
        if (definition.includeReferencePcb)
        {
            fCuboid(context, id + "refPcb", {
                "corner1" : vector(0 * millimeter, -100 * millimeter, 0 * millimeter),
                "corner2" : vector(100 * millimeter, 0 * millimeter, 1.55 * millimeter)
            });
            nameAndColor(context, qCreatedBy(id + "refPcb", EntityType.BODY), "REF_PCB_V1", color(0.08, 0.45, 0.22));

            if (definition.includeBatteryDrawer)
            {
                const dx = definition.drawerOpenOffset;
                const zBatBot = zBackFloor - 21.7 * millimeter; // zFloorTop + 0.1 mm
                fCuboid(context, id + "refBat", {
                    "corner1" : vector(28.0 * millimeter + dx, -82.0 * millimeter, zBatBot),
                    "corner2" : vector(100.0 * millimeter + dx, -48.0 * millimeter, zBatBot + 19.0 * millimeter)
                });
                nameAndColor(context, qCreatedBy(id + "refBat", EntityType.BODY), "REF_Bateria_2S_2200", color(0.15, 0.15, 0.18));
            }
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

function makeRoundedBoxX(context is Context, id is Id,
                         xMin is ValueWithUnits, xMax is ValueWithUnits,
                         yMin is ValueWithUnits, yMax is ValueWithUnits,
                         zMin is ValueWithUnits, zMax is ValueWithUnits,
                         r is ValueWithUnits) returns Query
{
    fCuboid(context, id + "b1", {
        "corner1" : vector(xMin, yMin + r, zMin),
        "corner2" : vector(xMax, yMax - r, zMax)
    });
    fCuboid(context, id + "b2", {
        "corner1" : vector(xMin, yMin, zMin + r),
        "corner2" : vector(xMax, yMax, zMax - r)
    });
    var parts = [
        qCreatedBy(id + "b1", EntityType.BODY),
        qCreatedBy(id + "b2", EntityType.BODY)
    ];
    const cy = [yMin + r, yMax - r, yMin + r, yMax - r];
    const cz = [zMin + r, zMin + r, zMax - r, zMax - r];
    for (var i = 0; i < 4; i += 1)
    {
        fCylinder(context, id + ("c" ~ i), {
            "bottomCenter" : vector(xMin, cy[i], cz[i]),
            "topCenter" : vector(xMax, cy[i], cz[i]),
            "radius" : r
        });
        parts = append(parts, qCreatedBy(id + ("c" ~ i), EntityType.BODY));
    }
    return doUnion(context, id + "u", parts);
}

function makeRoundedBoxY(context is Context, id is Id,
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
        "corner1" : vector(xMin, yMin, zMin + r),
        "corner2" : vector(xMax, yMax, zMax - r)
    });
    var parts = [
        qCreatedBy(id + "b1", EntityType.BODY),
        qCreatedBy(id + "b2", EntityType.BODY)
    ];
    const cx = [xMin + r, xMax - r, xMin + r, xMax - r];
    const cz = [zMin + r, zMin + r, zMax - r, zMax - r];
    for (var i = 0; i < 4; i += 1)
    {
        fCylinder(context, id + ("c" ~ i), {
            "bottomCenter" : vector(cx[i], yMin, cz[i]),
            "topCenter" : vector(cx[i], yMax, cz[i]),
            "radius" : r
        });
        parts = append(parts, qCreatedBy(id + ("c" ~ i), EntityType.BODY));
    }
    return doUnion(context, id + "u", parts);
}

/*
 * Part 01: 01_Base_Traseira (Rear tray +Z with stepped rim & 4x M3 standoffs)
 */
function buildBackTray(context is Context, id is Id,
                       xInMin is ValueWithUnits, xInMax is ValueWithUnits,
                       yInMin is ValueWithUnits, yInMax is ValueWithUnits,
                       xOutMin is ValueWithUnits, xOutMax is ValueWithUnits,
                       yOutMin is ValueWithUnits, yOutMax is ValueWithUnits,
                       rIn is ValueWithUnits, rOut is ValueWithUnits,
                       lipH is ValueWithUnits, stepT is ValueWithUnits, lipClear is ValueWithUnits,
                       zBackFloor is ValueWithUnits, zBackOuter is ValueWithUnits,
                       zPcbRest is ValueWithUnits, holes is array,
                       m3ScrewLen is ValueWithUnits,
                       includeBatteryDrawer is boolean) returns Query
{
    var outer = makeRoundedBoxZ(context, id + "outer",
        xOutMin, xOutMax, yOutMin, yOutMax, 0 * millimeter, zBackOuter, rOut);

    var cavity = makeRoundedBoxZ(context, id + "cavity",
        xInMin, xInMax, yInMin, yInMax, -1.0 * millimeter, zBackFloor, rIn);

    var groove = makeRoundedBoxZ(context, id + "groove",
        xInMin - stepT - lipClear, xInMax + stepT + lipClear,
        yInMin - stepT - lipClear, yInMax + stepT + lipClear,
        -1.0 * millimeter, lipH + 0.3 * millimeter, rIn + stepT + lipClear);

    var shell = doSubtract(context, id + "hollow", outer, [cavity, groove]);

    // Add 4x M3 standoffs + recessed counterbore sleeves sized to m3ScrewLen (~6.5 mm thread engagement into front boss)
    const minCboreFloor = zPcbRest + 2.4 * millimeter;
    const maxCboreFloor = zBackOuter - 3.2 * millimeter;
    var cboreFloor = m3ScrewLen - 6.5 * millimeter;
    if (cboreFloor < minCboreFloor)
    {
        cboreFloor = minCboreFloor;
    }
    if (cboreFloor > maxCboreFloor)
    {
        cboreFloor = maxCboreFloor;
    }

    var bossParts = [shell];
    for (var i = 0; i < 4; i += 1)
    {
        var h = holes[i];
        fCylinder(context, id + ("st" ~ i), {
            "bottomCenter" : vector(h[0], h[1], zPcbRest),
            "topCenter" : vector(h[0], h[1], zBackFloor + 0.6 * millimeter),
            "radius" : 3.2 * millimeter
        });
        bossParts = append(bossParts, qCreatedBy(id + ("st" ~ i), EntityType.BODY));

        if (cboreFloor < zBackFloor - 0.5 * millimeter)
        {
            const slvBot = (cboreFloor - 2.2 * millimeter > zPcbRest) ? (cboreFloor - 2.2 * millimeter) : zPcbRest;
            fCylinder(context, id + ("slv" ~ i), {
                "bottomCenter" : vector(h[0], h[1], slvBot),
                "topCenter" : vector(h[0], h[1], zBackFloor + 0.6 * millimeter),
                "radius" : 4.5 * millimeter
            });
            bossParts = append(bossParts, qCreatedBy(id + ("slv" ~ i), EntityType.BODY));
        }
    }
    var solid = doUnion(context, id + "addBoss", bossParts);

    // Drill M3 through-holes, rear screw head counterbores, and Quectel LC29H GPS corner keep-out trim at H1
    var cuts = [];
    fCuboid(context, id + "gpsKeepout", {
        "corner1" : vector(6.2 * millimeter, -38.5 * millimeter, 9.2 * millimeter),
        "corner2" : vector(33.0 * millimeter, -7.75 * millimeter, 16.5 * millimeter)
    });
    cuts = append(cuts, qCreatedBy(id + "gpsKeepout", EntityType.BODY));

    for (var i = 0; i < 4; i += 1)
    {
        var h = holes[i];
        fCylinder(context, id + ("bore" ~ i), {
            "bottomCenter" : vector(h[0], h[1], zPcbRest - 1.0 * millimeter),
            "topCenter" : vector(h[0], h[1], zBackOuter + 1.0 * millimeter),
            "radius" : 1.7 * millimeter
        });
        cuts = append(cuts, qCreatedBy(id + ("bore" ~ i), EntityType.BODY));

        fCylinder(context, id + ("cbore" ~ i), {
            "bottomCenter" : vector(h[0], h[1], cboreFloor),
            "topCenter" : vector(h[0], h[1], zBackOuter + 1.0 * millimeter),
            "radius" : 3.1 * millimeter
        });
        cuts = append(cuts, qCreatedBy(id + ("cbore" ~ i), EntityType.BODY));
    }

    const zSlotMin = zBackFloor - 23.7 * millimeter; // 15.5 mm at 42 mm depth (clears PCB Hall sensor & headers)
    if (includeBatteryDrawer)
    {
        // +X side drawer opening (Z=[zSlotMin..zBackFloor], Y=[-85.0..-45.0] clears M3 standoffs & GPS)
        const ySlotMin = -85.0 * millimeter;
        const ySlotMax = -45.0 * millimeter;

        fCuboid(context, id + "drwSlot", {
            "corner1" : vector(xInMax - 0.5 * millimeter, ySlotMin, zSlotMin),
            "corner2" : vector(xOutMax + 1.0 * millimeter, ySlotMax, zBackFloor + 0.1 * millimeter)
        });
        cuts = append(cuts, qCreatedBy(id + "drwSlot", EntityType.BODY));

        // 45-deg lead-in entry chamfers on -Y/+Y sides of +X slot for smooth drawer insertion
        const ch = 2.0 * millimeter;
        var skSlotCh = newSketchOnPlane(context, id + "skSlotCh", {
            "sketchPlane" : plane(vector(0 * millimeter, 0 * millimeter, zSlotMin), vector(0, 0, 1), vector(1, 0, 0))
        });
        skPolyline(skSlotCh, "chNeg", {
            "points" : [
                vector(xInMax + 0.4 * millimeter, ySlotMin + 0.1 * millimeter),
                vector(xOutMax + 0.5 * millimeter, ySlotMin - ch),
                vector(xOutMax + 0.5 * millimeter, ySlotMin + 0.1 * millimeter),
                vector(xInMax + 0.4 * millimeter, ySlotMin + 0.1 * millimeter)
            ]
        });
        skPolyline(skSlotCh, "chPos", {
            "points" : [
                vector(xInMax + 0.4 * millimeter, ySlotMax - 0.1 * millimeter),
                vector(xOutMax + 0.5 * millimeter, ySlotMax + ch),
                vector(xOutMax + 0.5 * millimeter, ySlotMax - 0.1 * millimeter),
                vector(xInMax + 0.4 * millimeter, ySlotMax - 0.1 * millimeter)
            ]
        });
        skSolve(skSlotCh);
        opExtrude(context, id + "extSlotCh", {
            "entities" : qSketchRegion(id + "skSlotCh"),
            "direction" : vector(0, 0, 1),
            "endBound" : BoundingType.BLIND,
            "endDepth" : zBackFloor + 0.1 * millimeter - zSlotMin
        });
        cuts = append(cuts, qCreatedBy(id + "extSlotCh", EntityType.BODY));
    }

    var trayCut = doSubtract(context, id + "final", solid, cuts);

    if (!includeBatteryDrawer)
    {
        return trayCut;
    }

    // Add internal drawer guide rails & rear spring abutment post on zBackFloor (0% supports!)
    const zRailMin = zSlotMin + 1.0 * millimeter;
    var drwAddParts = [trayCut];

    // -Y and +Y longitudinal guide rails (clear of X=101 inner wall, X=[24.0..101.0])
    fCuboid(context, id + "railNeg", {
        "corner1" : vector(24.0 * millimeter, -88.2 * millimeter, zRailMin),
        "corner2" : vector(xInMax + 0.2 * millimeter, -85.0 * millimeter, zBackFloor + 0.4 * millimeter)
    });
    drwAddParts = append(drwAddParts, qCreatedBy(id + "railNeg", EntityType.BODY));

    fCuboid(context, id + "railPos", {
        "corner1" : vector(24.0 * millimeter, -45.0 * millimeter, zRailMin),
        "corner2" : vector(xInMax + 0.2 * millimeter, -41.8 * millimeter, zBackFloor + 0.4 * millimeter)
    });
    drwAddParts = append(drwAddParts, qCreatedBy(id + "railPos", EntityType.BODY));

    // Central rear spring abutment post (+X face at X=19.0 mm; preloads compliant spring by 3 mm)
    fCuboid(context, id + "sprPost", {
        "corner1" : vector(15.0 * millimeter, -70.0 * millimeter, zSlotMin + 0.5 * millimeter),
        "corner2" : vector(19.0 * millimeter, -60.0 * millimeter, zBackFloor + 0.4 * millimeter)
    });
    drwAddParts = append(drwAddParts, qCreatedBy(id + "sprPost", EntityType.BODY));

    var trayWithGuides = doUnion(context, id + "addDrwGuides", drwAddParts);

    // Re-cut latch pockets into the newly added guide rails
    const zPktBot = zSlotMin + 4.0 * millimeter;
    const zPktTop = zSlotMin + 17.0 * millimeter;
    var railPkts = [];
    fCuboid(context, id + "railPktNeg", {
        "corner1" : vector(94.5 * millimeter, -86.6 * millimeter, zPktBot),
        "corner2" : vector(98.5 * millimeter, -84.8 * millimeter, zPktTop)
    });
    railPkts = append(railPkts, qCreatedBy(id + "railPktNeg", EntityType.BODY));

    fCuboid(context, id + "railPktPos", {
        "corner1" : vector(94.5 * millimeter, -45.2 * millimeter, zPktBot),
        "corner2" : vector(98.5 * millimeter, -43.4 * millimeter, zPktTop)
    });
    railPkts = append(railPkts, qCreatedBy(id + "railPktPos", EntityType.BODY));

    return doSubtract(context, id + "cutRailPkts", trayWithGuides, railPkts);
}

/*
 * Part 02: 02_Tampa_Frente (Front lid -Z with 3 stepped recesses, step-wall USB-C, & SMA holes)
 */
function buildFrontLid(context is Context, id is Id,
                       xInMin is ValueWithUnits, xInMax is ValueWithUnits,
                       yInMin is ValueWithUnits, yInMax is ValueWithUnits,
                       xOutMin is ValueWithUnits, xOutMax is ValueWithUnits,
                       yOutMin is ValueWithUnits, yOutMax is ValueWithUnits,
                       rIn is ValueWithUnits, rOut is ValueWithUnits,
                       lipH is ValueWithUnits, stepT is ValueWithUnits,
                       zFrontOuter is ValueWithUnits, zFrontCeil is ValueWithUnits,
                       holes is array,
                       joyHoleDia is ValueWithUnits,
                       smaDia is ValueWithUnits,
                       smaFlat is ValueWithUnits,
                       m3BossBore is ValueWithUnits,
                       includePwrCutouts is boolean) returns Query
{
    var outerBox = makeRoundedBoxZ(context, id + "outer",
        xOutMin, xOutMax, yOutMin, yOutMax, zFrontOuter, 0 * millimeter, rOut);

    // Interlocking lip protruding into +Z around inner perimeter
    var lipOuter = makeRoundedBoxZ(context, id + "lipOut",
        xInMin - stepT, xInMax + stepT, yInMin - stepT, yInMax + stepT,
        -0.5 * millimeter, lipH, rIn + stepT);

    var outerFull = doUnion(context, id + "withLip", [outerBox, lipOuter]);

    // --- 3 Stepped Exterior Recess Dimensions ---
    // Recess A: Servo & Power pins terrace (-X edge, Z = -6.0 mm)
    const xServoMax     = 31.0 * millimeter;
    const yServoMin     = -89.5 * millimeter;
    const yServoMax     = -62.5 * millimeter;
    const zServoOuter   = -6.0 * millimeter;
    const zServoInner   = -3.6 * millimeter;
    const stepWallA     = 2.4 * millimeter;

    // Recess B: PS5 Joystick terrace (+X edge, Z = -12.5 mm for full 360-deg thumbstick clearance)
    const xJoyMin       = 63.0 * millimeter;
    const yJoyMin       = -65.2 * millimeter;
    const yJoyMax       = -36.8 * millimeter;
    const zJoyOuter     = -12.5 * millimeter;
    const zJoyInner     = -10.1 * millimeter;
    const stepWallBX    = 2.2 * millimeter;
    const stepWallBYNeg = 1.8 * millimeter;
    const stepWallBYPos = 2.4 * millimeter; // Seals LCD cavity cleanly from Joystick recess

    // Recess C: Waveshare right-side USB terrace (+X edge, Z = -4.2 mm; USB-C window in vertical step wall X=[83.5..85.9])
    const xUsbStepIn    = 83.5 * millimeter;
    const xUsbStepOut   = 85.9 * millimeter;
    const yUsbMin       = -36.8 * millimeter;
    const yUsbMax       = -10.6 * millimeter;
    const zUsbOuter     = -4.2 * millimeter;
    const zUsbInner     = -1.8 * millimeter;
    const stepWallCY    = 2.4 * millimeter;

    // Carve 3 smooth rounded exterior recesses out of outerFull (open ends extend 10 mm past outer walls for crisp right-angled perimeter)
    var extServo = makeRoundedBoxZ(context, id + "extServo",
        xOutMin - 10.0 * millimeter, xServoMax,
        yServoMin, yServoMax,
        zFrontOuter - 2.0 * millimeter, zServoOuter,
        5.0 * millimeter);
    var extJoy = makeRoundedBoxZ(context, id + "extJoy",
        xJoyMin, xOutMax + 10.0 * millimeter,
        yJoyMin, yJoyMax,
        zFrontOuter - 2.0 * millimeter, zJoyOuter,
        5.0 * millimeter);
    // Split USB terrace in Z so (83.6, -36.8) is concave (R=4) below Z=-12.5 and convex (R=2.5) above Z=-12.5
    var extUsbLower = makeRoundedBoxZ(context, id + "extUsbLo",
        xUsbStepOut, xOutMax + 10.0 * millimeter,
        yUsbMin, yUsbMax,
        zJoyOuter - 0.1 * millimeter, zUsbOuter,
        4.0 * millimeter);
    var extUsbUpper = makeRoundedBoxZ(context, id + "extUsbHi",
        xUsbStepOut, xOutMax + 10.0 * millimeter,
        yUsbMin - 10.0 * millimeter, yUsbMax,
        zFrontOuter - 2.0 * millimeter, zJoyOuter,
        4.0 * millimeter);

    const rConv = 2.5 * millimeter;
    fCuboid(context, id + "convBox", {
        "corner1" : vector(xUsbStepOut - rConv, yUsbMin - 1.0 * millimeter, zFrontOuter - 2.0 * millimeter),
        "corner2" : vector(xUsbStepOut + 1.0 * millimeter, yUsbMin + rConv, zJoyOuter)
    });
    fCylinder(context, id + "convCyl", {
        "bottomCenter" : vector(xUsbStepOut - rConv, yUsbMin + rConv, zFrontOuter - 3.0 * millimeter),
        "topCenter" : vector(xUsbStepOut - rConv, yUsbMin + rConv, zJoyOuter + 1.0 * millimeter),
        "radius" : rConv
    });
    var convCornerCut = doSubtract(context, id + "convCut",
        qCreatedBy(id + "convBox", EntityType.BODY),
        [qCreatedBy(id + "convCyl", EntityType.BODY)]);

    var outerStepped = doSubtract(context, id + "stepExt", outerFull,
        [extServo, extJoy, extUsbLower, extUsbUpper, convCornerCut]);

    // Build inner cavity minus 3 concentric keep-out blocks so every terrace keeps >= 2.2 mm wall & deck
    var innerCavityFull = makeRoundedBoxZ(context, id + "cavity",
        xInMin, xInMax, yInMin, yInMax, zFrontCeil, lipH + 1.0 * millimeter, rIn);

    var keepServo = makeRoundedBoxZ(context, id + "keepServo",
        xInMin - 10.0 * millimeter, xServoMax + stepWallA,
        yServoMin - stepWallA, yServoMax + stepWallA,
        zFrontCeil - 2.0 * millimeter, zServoInner,
        5.0 * millimeter + stepWallA);
    var keepJoy = makeRoundedBoxZ(context, id + "keepJoy",
        xJoyMin - stepWallBX, xInMax + 10.0 * millimeter,
        yJoyMin - stepWallBYNeg, yJoyMax + stepWallBYPos,
        zFrontCeil - 2.0 * millimeter, zJoyInner,
        5.0 * millimeter + stepWallBX);
    var keepUsb = makeRoundedBoxZ(context, id + "keepUsb",
        xUsbStepIn, xInMax + 10.0 * millimeter,
        yUsbMin - stepWallCY, yUsbMax + stepWallCY,
        zFrontCeil - 2.0 * millimeter, zUsbInner,
        4.0 * millimeter + stepWallCY);
    var innerCavityStepped = doSubtract(context, id + "stepCav", innerCavityFull, [keepServo, keepJoy, keepUsb]);

    var shell = doSubtract(context, id + "hollow", outerStepped, [innerCavityStepped]);

    // Add 4x front M3 screw bosses reaching Z = 0.0 mm to clamp PCB against rear standoffs
    var bossParts = [shell];
    for (var i = 0; i < 4; i += 1)
    {
        var h = holes[i];
        fCylinder(context, id + ("fb" ~ i), {
            "bottomCenter" : vector(h[0], h[1], zFrontCeil - 0.5 * millimeter),
            "topCenter" : vector(h[0], h[1], 0 * millimeter),
            "radius" : 3.2 * millimeter
        });
        bossParts = append(bossParts, qCreatedBy(id + ("fb" ~ i), EntityType.BODY));
    }
    var solid = doUnion(context, id + "addBoss", bossParts);

    var cuts = [];

    // Pilot holes for M3 screws in front bosses (blind, 12 mm deep from Z=0)
    for (var i = 0; i < 4; i += 1)
    {
        var h = holes[i];
        fCylinder(context, id + ("pilot" ~ i), {
            "bottomCenter" : vector(h[0], h[1], -12.0 * millimeter),
            "topCenter" : vector(h[0], h[1], 1.0 * millimeter),
            "radius" : m3BossBore / 2
        });
        cuts = append(cuts, qCreatedBy(id + ("pilot" ~ i), EntityType.BODY));
    }

    // 1. Waveshare ESP32-C6-LCD-1.47 front window + shallow bezel relief (stops at xUsbStepIn)
    cuts = append(cuts, makeRoundedBoxZ(context, id + "lcdWin",
        43.8 * millimeter, 79.2 * millimeter,
        -32.2 * millimeter, -12.6 * millimeter,
        zFrontOuter - 1.5 * millimeter, zFrontCeil + 1.5 * millimeter,
        2.0 * millimeter));

    cuts = append(cuts, makeRoundedBoxZ(context, id + "lcdRelief",
        42.5 * millimeter, xUsbStepIn,
        -34.1 * millimeter, -10.5 * millimeter,
        zFrontCeil - 1.0 * millimeter, zFrontCeil + 1.5 * millimeter,
        1.5 * millimeter));

    // 2. Waveshare USB-C window IN THE VERTICAL STEP WALL (X=[83.5..85.9], Y=-22.4 mm, Z=-8.55 mm)
    cuts = append(cuts, makeRoundedBoxX(context, id + "usbcStepWin",
        xUsbStepIn - 2.0 * millimeter, xUsbStepOut + 2.0 * millimeter,
        -29.15 * millimeter, -15.65 * millimeter,
        -12.7 * millimeter, -4.4 * millimeter,
        2.4 * millimeter));

    // 3. PS5 RKJXV122400R Joystick opening through recessed joystick terrace (Z=[-12.5..-10.3])
    fCylinder(context, id + "joyCut", {
        "bottomCenter" : vector(78.25 * millimeter, -51.72 * millimeter, zJoyOuter - 2.0 * millimeter),
        "topCenter" : vector(78.25 * millimeter, -51.72 * millimeter, zJoyInner + 2.0 * millimeter),
        "radius" : joyHoleDia / 2
    });
    cuts = append(cuts, qCreatedBy(id + "joyCut", EntityType.BODY));

    // 4. Servo & Sensor Pins opening through recessed servo terrace (Z=[-6.0..-3.8])
    cuts = append(cuts, makeRoundedBoxZ(context, id + "servoWin",
        3.0 * millimeter, 29.5 * millimeter,
        -78.0 * millimeter, -66.0 * millimeter,
        zServoOuter - 2.0 * millimeter, zServoInner + 2.0 * millimeter,
        1.5 * millimeter));

    if (includePwrCutouts)
    {
        // J_PWR_SRV through recessed servo terrace (X=13.23..18.31, Y=-85.77..-83.23)
        cuts = append(cuts, makeRoundedBoxZ(context, id + "pwrSrvWin",
            11.5 * millimeter, 20.0 * millimeter,
            -87.5 * millimeter, -81.5 * millimeter,
            zServoOuter - 2.0 * millimeter, zServoInner + 2.0 * millimeter,
            1.2 * millimeter));
    }

    // 5. 2x D-Flat SMA Antenna Holes on -Z top-right area (near LoRa & DevKitC-1 for short pigtails)
    const antPts = [
        vector(66.5 * millimeter, -93.0 * millimeter),
        vector(83.5 * millimeter, -93.0 * millimeter)
    ];
    const smaR = smaDia / 2;
    for (var i = 0; i < 2; i += 1)
    {
        const cx = antPts[i][0];
        const cy = antPts[i][1];
        fCylinder(context, id + ("sma" ~ i), {
            "bottomCenter" : vector(cx, cy, zFrontOuter - 2.0 * millimeter),
            "topCenter" : vector(cx, cy, zFrontCeil + 2.0 * millimeter),
            "radius" : smaR
        });
        var smaTool = qCreatedBy(id + ("sma" ~ i), EntityType.BODY);
        if (smaFlat < smaDia)
        {
            const yFlat = cy - (smaFlat - smaR);
            fCuboid(context, id + ("smaTrim" ~ i), {
                "corner1" : vector(cx - smaR - 1.0 * millimeter, cy - smaR - 1.0 * millimeter, zFrontOuter - 3.0 * millimeter),
                "corner2" : vector(cx + smaR + 1.0 * millimeter, yFlat, zFrontCeil + 3.0 * millimeter)
            });
            smaTool = doSubtract(context, id + ("smaD" ~ i), smaTool, [qCreatedBy(id + ("smaTrim" ~ i), EntityType.BODY)]);
        }
        cuts = append(cuts, smaTool);
    }

    // 6. ESP32-C6-DevKitC-1 Dual USB-C Opening through -Y outer wall (centered at X=46.93, Z=-5.5 mm per soldered fit)
    cuts = append(cuts, makeRoundedBoxY(context, id + "c6UsbcWin",
        34.13 * millimeter, 59.73 * millimeter,
        yOutMin - 2.0 * millimeter, yInMin + 2.0 * millimeter,
        -9.4 * millimeter, -1.6 * millimeter,
        1.8 * millimeter));

    // 7. Top Micro Slide Switch (19.50x5.60 flange, 6.50x3.30 slot -> 6.70x3.50 w/ FDM tol, 15.00 mm hole pitch)
    const swCx = 21.0 * millimeter;
    const swCy = -96.45 * millimeter;
    const swSeatZ = zFrontCeil - 0.8 * millimeter; // -16.2 mm (1.8 mm solid front wall)

    cuts = append(cuts, makeRoundedBoxZ(context, id + "swSlot",
        swCx - 3.35 * millimeter, swCx + 3.35 * millimeter,
        swCy - 1.75 * millimeter, swCy + 1.75 * millimeter,
        zFrontOuter - 1.5 * millimeter, zFrontCeil + 1.5 * millimeter,
        0.6 * millimeter));

    cuts = append(cuts, makeRoundedBoxZ(context, id + "swSeat",
        swCx - 10.05 * millimeter, swCx + 10.05 * millimeter,
        swCy - 3.10 * millimeter, swCy + 3.10 * millimeter,
        swSeatZ, zFrontCeil + 1.5 * millimeter,
        1.0 * millimeter));

    var lidCut = doSubtract(context, id + "final", solid, cuts);

    // Interior heat-stake pins (Ø2.20 mm for Ø2.50 mm switch holes, 15.00 mm center-to-center pitch)
    const swPinX = [swCx - 7.50 * millimeter, swCx + 7.50 * millimeter];
    var swPinParts = [lidCut];
    for (var i = 0; i < 2; i += 1)
    {
        fCylinder(context, id + ("swPin" ~ i), {
            "bottomCenter" : vector(swPinX[i], swCy, swSeatZ - 0.8 * millimeter),
            "topCenter" : vector(swPinX[i], swCy, swSeatZ + 4.8 * millimeter),
            "radius" : 1.10 * millimeter
        });
        swPinParts = append(swPinParts, qCreatedBy(id + ("swPin" ~ i), EntityType.BODY));
    }

    return doUnion(context, id + "addSwPins", swPinParts);
}

/*
 * Part 03: 03_Tampa_Servos (Snap-in cover for Servo recess, open on -X left side for cable exit)
 */
function buildServoCover(context is Context, id is Id,
                         xOutMin is ValueWithUnits, xServoMax is ValueWithUnits,
                         yServoMin is ValueWithUnits, yServoMax is ValueWithUnits,
                         zFrontOuter is ValueWithUnits, zServoOuter is ValueWithUnits) returns Query
{
    const fitClr = 0.05 * millimeter;
    const covWall = 2.0 * millimeter;
    const rCov = 5.0 * millimeter - fitClr;

    const xMax = xServoMax - fitClr;
    const yMin = yServoMin + fitClr;
    const yMax = yServoMax - fitClr;

    var outer = makeRoundedBoxZ(context, id + "outer",
        xOutMin - 8.0 * millimeter, xMax, yMin, yMax,
        zFrontOuter, zServoOuter, rCov);

    // Friction/retention ribs on -Y/+Y side walls (+0.10 mm interference against recess walls)
    fCuboid(context, id + "rib0", {
        "corner1" : vector(4.0 * millimeter, yMin - 0.15 * millimeter, -15.0 * millimeter),
        "corner2" : vector(12.0 * millimeter, yMin + 0.50 * millimeter, -8.0 * millimeter)
    });
    fCuboid(context, id + "rib1", {
        "corner1" : vector(4.0 * millimeter, yMax - 0.50 * millimeter, -15.0 * millimeter),
        "corner2" : vector(12.0 * millimeter, yMax + 0.15 * millimeter, -8.0 * millimeter)
    });
    var outerWithRibs = doUnion(context, id + "addRibs",
        [outer, qCreatedBy(id + "rib0", EntityType.BODY), qCreatedBy(id + "rib1", EntityType.BODY)]);

    fCuboid(context, id + "trimL", {
        "corner1" : vector(xOutMin - 12.0 * millimeter, yMin - 2.0 * millimeter, zFrontOuter - 2.0 * millimeter),
        "corner2" : vector(xOutMin, yMax + 2.0 * millimeter, zServoOuter + 2.0 * millimeter)
    });

    var cav = makeRoundedBoxZ(context, id + "cav",
        xOutMin - 8.0 * millimeter, xMax - covWall,
        yMin + covWall, yMax - covWall,
        zFrontOuter + covWall, zServoOuter + 2.0 * millimeter,
        rCov - covWall);

    return doSubtract(context, id + "final", outerWithRibs,
        [qCreatedBy(id + "trimL", EntityType.BODY), cav]);
}

/*
 * Part 04: 04_Placa_Joystick (Thin finishing plate for Joystick recess surface)
 */
function buildJoystickPlate(context is Context, id is Id,
                            xJoyMin is ValueWithUnits, xOutMax is ValueWithUnits,
                            yJoyMin is ValueWithUnits, yJoyMax is ValueWithUnits,
                            zJoyOuter is ValueWithUnits, joyHoleDia is ValueWithUnits) returns Query
{
    const fitClr = 0.20 * millimeter;
    const plateT = 1.2 * millimeter;
    const rPlate = 5.0 * millimeter - fitClr;

    const xMin = xJoyMin + fitClr;
    const yMin = yJoyMin + fitClr;
    const yMax = yJoyMax - fitClr;

    var outer = makeRoundedBoxZ(context, id + "outer",
        xMin, xOutMax + 8.0 * millimeter, yMin, yMax,
        zJoyOuter - plateT, zJoyOuter, rPlate);

    fCuboid(context, id + "trimR", {
        "corner1" : vector(xOutMax, yMin - 2.0 * millimeter, zJoyOuter - plateT - 2.0 * millimeter),
        "corner2" : vector(xOutMax + 12.0 * millimeter, yMax + 2.0 * millimeter, zJoyOuter + 2.0 * millimeter)
    });

    fCylinder(context, id + "joyHole", {
        "bottomCenter" : vector(78.25 * millimeter, -51.72 * millimeter, zJoyOuter - plateT - 2.0 * millimeter),
        "topCenter" : vector(78.25 * millimeter, -51.72 * millimeter, zJoyOuter + 2.0 * millimeter),
        "radius" : joyHoleDia / 2
    });

    return doSubtract(context, id + "final", outer,
        [qCreatedBy(id + "trimR", EntityType.BODY), qCreatedBy(id + "joyHole", EntityType.BODY)]);
}

/*
 * Part 05: 05_Gaveta_Bateria (Spring-loaded +X side drawer for 72x34x19 mm 2S 2200mAh LiPo)
 * Prints flat on Z = 6.3 mm bottom face with 0% supports.
 */
function buildBatteryDrawer(context is Context, id is Id,
                            xInMax is ValueWithUnits, xOutMax is ValueWithUnits,
                            zBackFloor is ValueWithUnits,
                            drawerOpenOffset is ValueWithUnits) returns Query
{
    const dx = drawerOpenOffset;
    const zBot = zBackFloor - 23.4 * millimeter;     // 15.8 mm at 42 mm depth (0.3 mm above zSlotMin)
    const zFloorTop = zBot + 1.6 * millimeter;       // 17.4 mm; 21.0 mm clear to 38.4 mm for 19 mm LiPo
    const zWallTop = zBackFloor - 0.8 * millimeter;  // 38.4 mm at default 42 mm depth
    const zFaceTop = zBackFloor - 0.4 * millimeter;  // 38.8 mm

    const yMin = -84.85 * millimeter; // 0.15 mm/side snug sliding fit inside 40.0 mm slot/rails
    const yMax = -45.15 * millimeter;
    const wallT = 2.0 * millimeter;

    const xRear = 24.0 * millimeter + dx;
    const xLatchRoot = 80.5 * millimeter + dx;
    const xFaceIn = xInMax - 0.2 * millimeter + dx; // 100.8 mm
    const xFaceOut = xOutMax + dx;                  // 103.8 mm (flush with Base_Traseira)

    var parts = [];

    // 1. Drawer floor (Z = [6.3 .. 7.9] mm)
    fCuboid(context, id + "floor", {
        "corner1" : vector(xRear, yMin, zBot),
        "corner2" : vector(xFaceIn + 0.5 * millimeter, yMax, zFloorTop)
    });
    parts = append(parts, qCreatedBy(id + "floor", EntityType.BODY));

    // 2. Side walls up to latch root (X = [24.0 .. 80.5] mm; leaves 74.8 x 35.2 mm pocket)
    fCuboid(context, id + "wallNeg", {
        "corner1" : vector(xRear, yMin, zBot),
        "corner2" : vector(xLatchRoot, yMin + wallT, zWallTop)
    });
    parts = append(parts, qCreatedBy(id + "wallNeg", EntityType.BODY));

    fCuboid(context, id + "wallPos", {
        "corner1" : vector(xRear, yMax - wallT, zBot),
        "corner2" : vector(xLatchRoot, yMax, zWallTop)
    });
    parts = append(parts, qCreatedBy(id + "wallPos", EntityType.BODY));

    // 3. Rear backstop posts with central 24 mm open-top wire channel (Y = [-77.0 .. -53.0] open)
    fCuboid(context, id + "rearNeg", {
        "corner1" : vector(xRear, yMin, zBot),
        "corner2" : vector(xRear + wallT, -77.0 * millimeter, zWallTop)
    });
    parts = append(parts, qCreatedBy(id + "rearNeg", EntityType.BODY));

    fCuboid(context, id + "rearPos", {
        "corner1" : vector(xRear, -53.0 * millimeter, zBot),
        "corner2" : vector(xRear + wallT, yMax, zWallTop)
    });
    parts = append(parts, qCreatedBy(id + "rearPos", EntityType.BODY));

    // 4. Flush front faceplate (X = [100.8 .. 103.8] mm)
    fCuboid(context, id + "face", {
        "corner1" : vector(xFaceIn, yMin, zBot),
        "corner2" : vector(xFaceOut, yMax, zFaceTop)
    });
    parts = append(parts, qCreatedBy(id + "face", EntityType.BODY));

    var baseBody = doUnion(context, id + "baseU", parts);

    // Cut arched finger-pinch relief notches at +/-Y ends of faceplate (arch prints cleanly without 90-deg overhang)
    const xPinchStart = xFaceIn - 0.5 * millimeter;
    const xPinchDepth = (xFaceOut + 0.5 * millimeter) - xPinchStart;
    const zArchBase = zBot + 16.2 * millimeter; // 32.0 mm at 42 mm depth
    const zArchMid  = zArchBase + 2.6 * millimeter;
    const zArchTop  = zArchBase + 3.7 * millimeter;

    var skPinch = newSketchOnPlane(context, id + "skPinch", {
        "sketchPlane" : plane(vector(xPinchStart, 0 * millimeter, 0 * millimeter), vector(1, 0, 0), vector(0, 1, 0))
    });
    // -Y arched pinch cutout (starts at zArchBase on supported inner wall, curves up-outward to zArchTop)
    skLineSegment(skPinch, "pnL", {
        "start" : vector(yMin - 0.5 * millimeter, zBot - 0.5 * millimeter),
        "end"   : vector(yMin - 0.5 * millimeter, zArchTop)
    });
    skArc(skPinch, "pnArc", {
        "start" : vector(yMin - 0.5 * millimeter, zArchTop),
        "mid"   : vector(yMin + 2.1 * millimeter, zArchMid),
        "end"   : vector(yMin + 3.2 * millimeter, zArchBase)
    });
    skLineSegment(skPinch, "pnR", {
        "start" : vector(yMin + 3.2 * millimeter, zArchBase),
        "end"   : vector(yMin + 3.2 * millimeter, zBot - 0.5 * millimeter)
    });
    skLineSegment(skPinch, "pnB", {
        "start" : vector(yMin + 3.2 * millimeter, zBot - 0.5 * millimeter),
        "end"   : vector(yMin - 0.5 * millimeter, zBot - 0.5 * millimeter)
    });

    // +Y arched pinch cutout (starts at zArchBase on supported inner wall, curves up-outward to zArchTop)
    skLineSegment(skPinch, "ppR", {
        "start" : vector(yMax + 0.5 * millimeter, zBot - 0.5 * millimeter),
        "end"   : vector(yMax + 0.5 * millimeter, zArchTop)
    });
    skArc(skPinch, "ppArc", {
        "start" : vector(yMax + 0.5 * millimeter, zArchTop),
        "mid"   : vector(yMax - 2.1 * millimeter, zArchMid),
        "end"   : vector(yMax - 3.2 * millimeter, zArchBase)
    });
    skLineSegment(skPinch, "ppL", {
        "start" : vector(yMax - 3.2 * millimeter, zArchBase),
        "end"   : vector(yMax - 3.2 * millimeter, zBot - 0.5 * millimeter)
    });
    skLineSegment(skPinch, "ppB", {
        "start" : vector(yMax - 3.2 * millimeter, zBot - 0.5 * millimeter),
        "end"   : vector(yMax + 0.5 * millimeter, zBot - 0.5 * millimeter)
    });
    skSolve(skPinch);

    opExtrude(context, id + "extPinch", {
        "entities" : qSketchRegion(id + "skPinch"),
        "direction" : vector(1, 0, 0),
        "endBound" : BoundingType.BLIND,
        "endDepth" : xPinchDepth
    });

    var bodyTrimmed = doSubtract(context, id + "faceTrim", baseBody, [qCreatedBy(id + "extPinch", EntityType.BODY)]);

    // 5. Dual compliant side snap-latch flexure arms + teeth + finger-pinch tabs
    //    Arm thickness 1.3 mm leaves 1.3 mm inward flex gap clear of 34 mm battery (Y = [-82..-48]);
    //    arms sit on zBot (6.3 mm) for 0% support printing.
    var springParts = [bodyTrimmed];
    const armT = 1.3 * millimeter;
    const zLatchTop = zArchBase;
    const zToothBot = zBot + 4.2 * millimeter;

    // -Y latch arm, +Y latch arm (1.3 mm flexure inside case), ergonomic rounded finger pads, & ramped teeth
    fCuboid(context, id + "armNeg", {
        "corner1" : vector(xLatchRoot - 1.0 * millimeter, yMin, zBot),
        "corner2" : vector(xFaceOut + 0.2 * millimeter, yMin + armT, zLatchTop)
    });
    springParts = append(springParts, qCreatedBy(id + "armNeg", EntityType.BODY));

    fCuboid(context, id + "armPos", {
        "corner1" : vector(xLatchRoot - 1.0 * millimeter, yMax - armT, zBot),
        "corner2" : vector(xFaceOut + 0.2 * millimeter, yMax, zLatchTop)
    });
    springParts = append(springParts, qCreatedBy(id + "armPos", EntityType.BODY));

    // Ergonomic flared & rounded pinch pads (+4.7 mm past xFaceOut, 0% supports on zBot = 6.3 mm)
    var skPads = newSketchOnPlane(context, id + "skPads", {
        "sketchPlane" : plane(vector(0 * millimeter, 0 * millimeter, zBot), vector(0, 0, 1), vector(1, 0, 0))
    });
    const xPad0 = xFaceOut - 0.2 * millimeter;
    const xPad1 = xFaceOut + 0.8 * millimeter;
    const xPad2 = xFaceOut + 3.5 * millimeter;
    const xPadTip = xFaceOut + 4.7 * millimeter;
    const flare = 1.0 * millimeter;

    // -Y ergonomic pad
    skLineSegment(skPads, "pn1", { "start" : vector(xPad0, yMin), "end" : vector(xPad1, yMin - flare) });
    skLineSegment(skPads, "pn2", { "start" : vector(xPad1, yMin - flare), "end" : vector(xPad2, yMin - flare) });
    skArc(skPads, "pnNose", {
        "start" : vector(xPad2, yMin - flare),
        "mid"   : vector(xPadTip, yMin + (armT - flare) * 0.5),
        "end"   : vector(xPad2, yMin + armT)
    });
    skLineSegment(skPads, "pn3", { "start" : vector(xPad2, yMin + armT), "end" : vector(xPad0, yMin + armT) });
    skLineSegment(skPads, "pn4", { "start" : vector(xPad0, yMin + armT), "end" : vector(xPad0, yMin) });

    // +Y ergonomic pad
    skLineSegment(skPads, "pp1", { "start" : vector(xPad0, yMax), "end" : vector(xPad1, yMax + flare) });
    skLineSegment(skPads, "pp2", { "start" : vector(xPad1, yMax + flare), "end" : vector(xPad2, yMax + flare) });
    skArc(skPads, "ppNose", {
        "start" : vector(xPad2, yMax + flare),
        "mid"   : vector(xPadTip, yMax - (armT - flare) * 0.5),
        "end"   : vector(xPad2, yMax - armT)
    });
    skLineSegment(skPads, "pp3", { "start" : vector(xPad2, yMax - armT), "end" : vector(xPad0, yMax - armT) });
    skLineSegment(skPads, "pp4", { "start" : vector(xPad0, yMax - armT), "end" : vector(xPad0, yMax) });
    skSolve(skPads);

    opExtrude(context, id + "extPads", {
        "entities" : qSketchRegion(id + "skPads"),
        "direction" : vector(0, 0, 1),
        "endBound" : BoundingType.BLIND,
        "endDepth" : zLatchTop - zBot
    });
    springParts = append(springParts, qCreatedBy(id + "extPads", EntityType.BODY));

    // Vertical grip ribs on outer faces of ergonomic pads
    const ribX = [xFaceOut + 1.5 * millimeter, xFaceOut + 2.7 * millimeter];
    for (var i = 0; i < 2; i += 1)
    {
        fCylinder(context, id + ("ribNeg" ~ i), {
            "bottomCenter" : vector(ribX[i], yMin - flare, zBot),
            "topCenter" : vector(ribX[i], yMin - flare, zLatchTop),
            "radius" : 0.4 * millimeter
        });
        springParts = append(springParts, qCreatedBy(id + ("ribNeg" ~ i), EntityType.BODY));

        fCylinder(context, id + ("ribPos" ~ i), {
            "bottomCenter" : vector(ribX[i], yMax + flare, zBot),
            "topCenter" : vector(ribX[i], yMax + flare, zLatchTop),
            "radius" : 0.4 * millimeter
        });
        springParts = append(springParts, qCreatedBy(id + ("ribPos" ~ i), EntityType.BODY));
    }

    // Ramped latch teeth (lead-in ramp on -X side for smooth push-to-close)
    var skTeeth = newSketchOnPlane(context, id + "skTeeth", {
        "sketchPlane" : plane(vector(0 * millimeter, 0 * millimeter, zToothBot), vector(0, 0, 1), vector(1, 0, 0))
    });
    skPolyline(skTeeth, "tNeg", {
        "points" : [
            vector(93.0 * millimeter + dx, yMin + 0.2 * millimeter),
            vector(95.5 * millimeter + dx, yMin - 1.0 * millimeter),
            vector(98.0 * millimeter + dx, yMin - 1.0 * millimeter),
            vector(98.0 * millimeter + dx, yMin + 0.2 * millimeter),
            vector(93.0 * millimeter + dx, yMin + 0.2 * millimeter)
        ]
    });
    skPolyline(skTeeth, "tPos", {
        "points" : [
            vector(93.0 * millimeter + dx, yMax - 0.2 * millimeter),
            vector(95.5 * millimeter + dx, yMax + 1.0 * millimeter),
            vector(98.0 * millimeter + dx, yMax + 1.0 * millimeter),
            vector(98.0 * millimeter + dx, yMax - 0.2 * millimeter),
            vector(93.0 * millimeter + dx, yMax - 0.2 * millimeter)
        ]
    });
    skSolve(skTeeth);
    opExtrude(context, id + "extTeeth", {
        "entities" : qSketchRegion(id + "skTeeth"),
        "direction" : vector(0, 0, 1),
        "endBound" : BoundingType.BLIND,
        "endDepth" : zLatchTop - zToothBot
    });
    springParts = append(springParts, qCreatedBy(id + "extTeeth", EntityType.BODY));

    // 6. Rear wavy serpentine ejector spring (0.90 mm thin ribbon, Z = [zBot .. zBot + 5.5] mm, 0% supports)
    //    3.0 mm preload/travel vs X = 19.0 mm post (low stress in ABS, crisp pop-out)
    const zSprTop = zBot + 5.5 * millimeter;
    const xPadMin = 16.0 * millimeter + dx;
    const xPadMax = 17.5 * millimeter + dx;

    fCuboid(context, id + "sprPad", {
        "corner1" : vector(xPadMin, -70.0 * millimeter, zBot),
        "corner2" : vector(xPadMax, -60.0 * millimeter, zSprTop)
    });
    springParts = append(springParts, qCreatedBy(id + "sprPad", EntityType.BODY));

    const yCenter = -65.0 * millimeter;
    const hSpr = 0.45 * millimeter;  // 0.90 mm total ribbon thickness
    const rSpr = 2.30 * millimeter;  // centerline bend radius (R_in = 1.85 mm, R_out = 2.75 mm)
    const rOut = rSpr + hSpr;
    const rIn  = rSpr - hSpr;
    const s45  = 0.70710678;

    var skSpr = newSketchOnPlane(context, id + "skSpr", {
        "sketchPlane" : plane(vector(0 * millimeter, 0 * millimeter, zBot), vector(0, 0, 1), vector(1, 0, 0))
    });
    for (var sIdx = 0; sIdx < 2; sIdx += 1)
    {
        const s = (sIdx == 0) ? -1 : 1;
        const p = "w" ~ sIdx ~ "_";
        const x1 = 19.2 * millimeter + dx;
        const x2 = 20.8 * millimeter + dx;
        const x3 = 19.1 * millimeter + dx;

        // Outer/top offset path from rear post to sprPad
        skLineSegment(skSpr, p ~ "L1", {
            "start" : vector(xRear + 0.5 * millimeter, yCenter + s * (17.0 * millimeter + hSpr)),
            "end"   : vector(x1, yCenter + s * (17.0 * millimeter + hSpr))
        });
        skArc(skSpr, p ~ "A1", {
            "start" : vector(x1, yCenter + s * (17.0 * millimeter + hSpr)),
            "mid"   : vector(x1 - rOut, yCenter + s * 14.7 * millimeter),
            "end"   : vector(x1, yCenter + s * (12.4 * millimeter - hSpr))
        });
        skLineSegment(skSpr, p ~ "L2", {
            "start" : vector(x1, yCenter + s * (12.4 * millimeter - hSpr)),
            "end"   : vector(x2, yCenter + s * (12.4 * millimeter - hSpr))
        });
        skArc(skSpr, p ~ "A2", {
            "start" : vector(x2, yCenter + s * (12.4 * millimeter - hSpr)),
            "mid"   : vector(x2 + rIn, yCenter + s * 10.1 * millimeter),
            "end"   : vector(x2, yCenter + s * (7.8 * millimeter + hSpr))
        });
        skLineSegment(skSpr, p ~ "L3", {
            "start" : vector(x2, yCenter + s * (7.8 * millimeter + hSpr)),
            "end"   : vector(x3, yCenter + s * (7.8 * millimeter + hSpr))
        });
        skArc(skSpr, p ~ "A3", {
            "start" : vector(x3, yCenter + s * (7.8 * millimeter + hSpr)),
            "mid"   : vector(x3 - rOut * s45, yCenter + s * (5.5 * millimeter + rOut * s45)),
            "end"   : vector(x3 - rOut, yCenter + s * 5.5 * millimeter)
        });
        skLineSegment(skSpr, p ~ "L4", {
            "start" : vector(x3 - rOut, yCenter + s * 5.5 * millimeter),
            "end"   : vector(x3 - rOut, yCenter + s * 3.5 * millimeter)
        });

        // Cap at sprPad
        skLineSegment(skSpr, p ~ "C1", {
            "start" : vector(x3 - rOut, yCenter + s * 3.5 * millimeter),
            "end"   : vector(x3 - rIn, yCenter + s * 3.5 * millimeter)
        });

        // Inner/bottom offset path back to rear post
        skLineSegment(skSpr, p ~ "L5", {
            "start" : vector(x3 - rIn, yCenter + s * 3.5 * millimeter),
            "end"   : vector(x3 - rIn, yCenter + s * 5.5 * millimeter)
        });
        skArc(skSpr, p ~ "A4", {
            "start" : vector(x3 - rIn, yCenter + s * 5.5 * millimeter),
            "mid"   : vector(x3 - rIn * s45, yCenter + s * (5.5 * millimeter + rIn * s45)),
            "end"   : vector(x3, yCenter + s * (7.8 * millimeter - hSpr))
        });
        skLineSegment(skSpr, p ~ "L6", {
            "start" : vector(x3, yCenter + s * (7.8 * millimeter - hSpr)),
            "end"   : vector(x2, yCenter + s * (7.8 * millimeter - hSpr))
        });
        skArc(skSpr, p ~ "A5", {
            "start" : vector(x2, yCenter + s * (7.8 * millimeter - hSpr)),
            "mid"   : vector(x2 + rOut, yCenter + s * 10.1 * millimeter),
            "end"   : vector(x2, yCenter + s * (12.4 * millimeter + hSpr))
        });
        skLineSegment(skSpr, p ~ "L7", {
            "start" : vector(x2, yCenter + s * (12.4 * millimeter + hSpr)),
            "end"   : vector(x1, yCenter + s * (12.4 * millimeter + hSpr))
        });
        skArc(skSpr, p ~ "A6", {
            "start" : vector(x1, yCenter + s * (12.4 * millimeter + hSpr)),
            "mid"   : vector(x1 - rIn, yCenter + s * 14.7 * millimeter),
            "end"   : vector(x1, yCenter + s * (17.0 * millimeter - hSpr))
        });
        skLineSegment(skSpr, p ~ "L8", {
            "start" : vector(x1, yCenter + s * (17.0 * millimeter - hSpr)),
            "end"   : vector(xRear + 0.5 * millimeter, yCenter + s * (17.0 * millimeter - hSpr))
        });

        // Cap at rear post
        skLineSegment(skSpr, p ~ "C2", {
            "start" : vector(xRear + 0.5 * millimeter, yCenter + s * (17.0 * millimeter - hSpr)),
            "end"   : vector(xRear + 0.5 * millimeter, yCenter + s * (17.0 * millimeter + hSpr))
        });
    }
    skSolve(skSpr);

    opExtrude(context, id + "extSpr", {
        "entities" : qSketchRegion(id + "skSpr"),
        "direction" : vector(0, 0, 1),
        "endBound" : BoundingType.BLIND,
        "endDepth" : zSprTop - zBot
    });
    springParts = append(springParts, qCreatedBy(id + "extSpr", EntityType.BODY));

    return doUnion(context, id + "final", springParts);
}
