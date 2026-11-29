FeatureScript 3112;
import(path : "onshape/std/common.fs", version : "3112.0");
QUADRANTES_BOIA::import(path : "a88c1a3b6d354bf07a7f8513", version : "074501385ae195002c208f49");
RUDDER_GEAR::import(path : "95345844bc45dd6f1a0c4c29", version : "f61c170097c5be0be1459cad");

/*
 * WindDragons Rover — Redesigned Buoy Quadrants V2 (Bambu X1 Carbon Printable)
 *
 * Derives the exact Sketch 1 buoy shell, seam alignment lugs, and anchor winch
 * mount live from "quadrantes boia" (a88c1a3b6d354bf07a7f8513) and both
 * 26T + 52T herringbone rudder gears live from "rudder gear" (95345844bc45dd6f1a0c4c29).
 *
 * Quadrants Produced:
 *   01_Quadrante_Bateria : +X/+Y quadrant (untouched clean battery bay)
 *   02_Quadrante_Ancora  : +X/-Y quadrant (existing anchor winch mount preserved)
 *   03_Quadrante_Placa   : -X/+Y quadrant (custom raised cradle for Carrier_V1_Case_3D 107.6x107.6x50 mm)
 *   04_Quadrante_Motor   : -X/-Y quadrant (wide Ø23.6 mm waterproof standpipe + guided -25 deg sliding rail base & M3 jacking screw wall)
 *
 * Printable Quick-Release Motor/Rudder Parts (1:2 overdrive: 52T servo -> 26T shaft for 360 deg from 180 deg servo):
 *   05_Engrenagem_26T_V2        : Permanent 26T herringbone gear on standpipe (self-retained by 52T double-helix + spigot)
 *   06_Engrenagem_52T_Servo     : 52T herringbone drive gear mounted on MG996R servo
 *   07_Camisa_Berco_Motor       : One-piece Ø23.0 mm sleeve + Ø58x20 mm bottom thruster mount (inward 50x10x5 mm pocket)
 *   08_Trava_Engate_Rapido      : Tool-free side-entry snap-fit keyed C-coupler (slides in from +Y)
 *   09_Suporte_Servo_Ajustavel  : Sliding MG996R servo sled (+/-2.5 mm gear mesh adjustment along -25 deg gear center line,
 *                                 2x accessible M3 clamping slots outside 52T shadow + captive 22.6 deg dovetail + rear M3 jacking screw)
 */

export const CASE_CLEAR_BOUNDS = { (millimeter) : [0.1, 0.4, 2.0] } as LengthBoundSpec;
export const PIPE_BORE_BOUNDS  = { (millimeter) : [21.0, 23.6, 25.0] } as LengthBoundSpec;
export const SLEEVE_CLR_BOUNDS = { (millimeter) : [0.1, 0.3, 1.0] } as LengthBoundSpec;
export const COUPLER_CLR_BOUNDS = { (millimeter) : [0.05, 0.10, 0.40] } as LengthBoundSpec;
export const TUBE_BORE_BOUNDS  = { (millimeter) : [9.8, 10.2, 11.0] } as LengthBoundSpec;
export const SHAFT_X_BOUNDS    = { (millimeter) : [-140.0, -114.0, -85.0] } as LengthBoundSpec;
export const SHAFT_Y_BOUNDS    = { (millimeter) : [-110.0, -74.0, -55.0] } as LengthBoundSpec;
export const MESH_OFF_BOUNDS   = { (millimeter) : [-2.0, 0.0, 2.0] } as LengthBoundSpec;
export const SEAL_INT_BOUNDS   = { (millimeter) : [-0.2, 0.1, 0.4] } as LengthBoundSpec;
export const WELL_ID_BOUNDS    = { (millimeter) : [104.0, 134.0, 138.0] } as LengthBoundSpec;
export const WELL_LIFT_BOUNDS  = { (millimeter) : [0.0, 20.0, 25.0] } as LengthBoundSpec;
export const WELL_WALL_BOUNDS  = { (millimeter) : [80.0, 85.0, 125.0] } as LengthBoundSpec;

annotation { "Feature Type Name" : "WindDragons Buoy Quadrants V2" }
export const windDragonsBuoyQuadrantsV2 = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Include Reference Hardware", "Default" : true }
        definition.includeReferenceHardware is boolean;

        annotation { "Name" : "Test Island Mode (Ilha de Teste)", "Default" : false }
        definition.testIslandMode is boolean;

        annotation { "Name" : "Case Cradle Per-Side Clearance" }
        isLength(definition.caseClear, CASE_CLEAR_BOUNDS);

        annotation { "Name" : "Standpipe Bore Dia (passes MR60-M)" }
        isLength(definition.pipeBoreDia, PIPE_BORE_BOUNDS);

        annotation { "Name" : "Sleeve Radial Clearance" }
        isLength(definition.sleeveRadialClr, SLEEVE_CLR_BOUNDS);

        annotation { "Name" : "Quick Coupler Clearance (08_Trava)" }
        isLength(definition.couplerClr, COUPLER_CLR_BOUNDS);

        annotation { "Name" : "Carbon Tube Socket Bore" }
        isLength(definition.tubeBoreDia, TUBE_BORE_BOUNDS);

        annotation { "Name" : "Rudder Shaft Axis X" }
        isLength(definition.shaftX, SHAFT_X_BOUNDS);

        annotation { "Name" : "Rudder Shaft Axis Y" }
        isLength(definition.shaftY, SHAFT_Y_BOUNDS);

        annotation { "Name" : "Servo Mesh Offset (along gear axis)" }
        isLength(definition.meshOffset, MESH_OFF_BOUNDS);

        annotation { "Name" : "TPU90A Seal Radial Interference" }
        isLength(definition.sealInterf, SEAL_INT_BOUNDS);

        annotation { "Name" : "Central Well Inner Diameter (134mm for 2-2.8kg Sand Anchor)" }
        isLength(definition.wellID, WELL_ID_BOUNDS);

        annotation { "Name" : "Top Collar Vertical Lift (+20mm -> Z=207mm, extended slope)" }
        isLength(definition.wellLift, WELL_LIFT_BOUNDS);

        annotation { "Name" : "Fixed Well Wall Height (85mm for winch extraction)" }
        isLength(definition.wellWallTop, WELL_WALL_BOUNDS);

        annotation { "Name" : "Use Compact Winch V2 Dovetail Rail (Q2)", "Default" : true }
        definition.useCompactWinchV2 is boolean;
    }
    {
        const zAxis = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));

        // =========================================================================
        // 1. Shared Rudder / Servo Coordinates & Reference Frames
        // =========================================================================
        const xs = definition.shaftX;
        const ys = definition.shaftY;
        const gearAng = -45.0 * degree; // Rotated from -25 to -45 deg -> +25.8 mm clear of Ø140 mm well!
        const xm = xs + 58.5 * millimeter * cos(gearAng); // Nominal 26T + 52T m1.5 center distance
        const ym = ys + 58.5 * millimeter * sin(gearAng);
        const xmEff = xm + definition.meshOffset * cos(gearAng);
        const ymEff = ym + definition.meshOffset * sin(gearAng);

        const servoFrame = getServoFrame(xm, ym, gearAng);
        const servoSledFrame = servoFrame * transform(vector(definition.meshOffset, 0 * millimeter, 0 * millimeter));

        const sleeveOD = definition.pipeBoreDia - 2 * definition.sleeveRadialClr;
        const pipeOD = 34.0 * millimeter;
        const spigotOD = 28.6 * millimeter;
        const zShoulder = 77.0 * millimeter;
        const zSpigotTop = 82.0 * millimeter;
        const zGearBot = 82.0 * millimeter;

        var qMotorOut = qNothing();

        if (definition.testIslandMode)
        {
            // Compact 160 x 92 x 5 mm rounded flat-bottom baseplate (zero supports, ~2h print)
            var qIslandBase = makeRoundedBoxZ(context, id + "islandBase",
                -102.0 * millimeter, 58.0 * millimeter,
                -49.0 * millimeter, 43.0 * millimeter,
                0.0 * millimeter, 5.0 * millimeter,
                14.0 * millimeter);
            opTransform(context, id + "placeIslandBase", {
                "bodies" : qIslandBase,
                "transform" : servoFrame
            });
            qMotorOut = buildMotorQuadrant(context, id + "motor", qIslandBase,
                xs, ys, servoFrame, definition.pipeBoreDia, pipeOD, spigotOD, zShoulder, zSpigotTop);
            nameAndColor(context, qMotorOut, "00_Ilha_Teste_Mecanismo", color(0.45, 0.58, 0.72));
        }
        else
        {
            // =========================================================================
            // 1B. Live-derive base quadrants from "quadrantes boia"
            // =========================================================================
            var buoyCtx = QUADRANTES_BOIA::build();
            opMergeContexts(context, id + "buoyImport", { "contextFrom" : buoyCtx });

            var allBuoyBodies = qCreatedBy(id + "buoyImport", EntityType.BODY);
            var nonSolidBuoy = qSubtraction(allBuoyBodies, qBodyType(allBuoyBodies, BodyType.SOLID));
            var importedBodies = evaluateQuery(context, qBodyType(allBuoyBodies, BodyType.SOLID));
            var qBateria = qNothing();
            var qAncora  = qNothing();
            var qPlaca   = qNothing();
            var trash    = evaluateQuery(context, nonSolidBuoy);

            for (var b in importedBodies)
            {
                var bb = evBox3d(context, { "topology" : b, "tight" : true });
                var dx = bb.maxCorner[0] - bb.minCorner[0];
                var dy = bb.maxCorner[1] - bb.minCorner[1];
                var dz = bb.maxCorner[2] - bb.minCorner[2];
                var cx = (bb.minCorner[0] + bb.maxCorner[0]) / 2;
                var cy = (bb.minCorner[1] + bb.maxCorner[1]) / 2;

                if (dx > 180 * millimeter && dy > 180 * millimeter && dz > 150 * millimeter)
                {
                    if (cx > 0 * millimeter && cy > 0 * millimeter)
                    {
                        qBateria = b;
                    }
                    else if (cx > 0 * millimeter && cy < 0 * millimeter)
                    {
                        qAncora = b;
                    }
                    else if (cx < 0 * millimeter && cy > 0 * millimeter)
                    {
                        qPlaca = b;
                    }
                    else
                    {
                        trash = append(trash, b);
                    }
                }
                else
                {
                    trash = append(trash, b);
                }
            }

            if (size(trash) > 0)
            {
                opDeleteBodies(context, id + "delUnusedBuoy", {
                    "entities" : qUnion(trash)
                });
            }

            // Clone clean Battery quadrant into Q2 (-90 deg -> +X/-Y) and Q4 (180 deg -> -X/-Y)
            // so we can place the shifted winch pedestal cleanly on Q2 and rudder standpipe cleanly on Q4!
            opPattern(context, id + "cloneCleanQuads", {
                "entities" : qBateria,
                "transforms" : [
                    rotationAround(zAxis, -90 * degree),
                    rotationAround(zAxis, 180 * degree)
                ],
                "instanceNames" : ["ancoraBase", "motorBase"]
            });
            var qAncoraClean = qCreatedBy(id + "cloneCleanQuads", EntityType.BODY);
            // Delete the original unshifted qAncora so only our clean cloned Q2 remains
            opDeleteBodies(context, id + "delOldAncora", { "entities" : qAncora });

            var clonedList = evaluateQuery(context, qAncoraClean);
            var qAncoraBase = qNothing();
            var qMotorBase  = qNothing();
            for (var cb in clonedList)
            {
                var cbb = evBox3d(context, { "topology" : cb, "tight" : true });
                var ccx = (cbb.minCorner[0] + cbb.maxCorner[0]) / 2;
                if (ccx > 0 * millimeter)
                {
                    qAncoraBase = cb;
                }
                else
                {
                    qMotorBase = cb;
                }
            }

            // Upgrade all 4 quadrants: enlarged central well (ID = wellID, OD = wellID + 6 mm, Z = 0..wellWallTop),
            // relocated 4x M3 well-lid bosses (R = wellID/2 + 7 mm at 6.399 + k*90 deg), and raised top collar (+wellLift)
            // Note: keeping fixed well wall at Z=85 mm (with +35 mm integrated riser on Well_Lid_V2) frees +7.4 mm continuous
            // 3D extraction path to insert/remove the complete well winch assembly through the top hatch!
            const wellRIn    = definition.wellID / 2;
            const wellROut   = wellRIn + 3.0 * millimeter;
            const zWellTop   = definition.wellWallTop;
            const zCollarTop = 187.0 * millimeter + definition.wellLift;

            var qBatUpg = upgradeQuadrantWellAndCollar(context, id + "upgQ1", qBateria, 1, 1, 6.399 * degree,
                wellRIn, wellROut, zWellTop, zCollarTop);
            var qBatOut = buildElectronicsQuadrant(context, id + "placa", qBatUpg, definition.caseClear);
            nameAndColor(context, qBatOut, "01_Quadrante_Bateria", color(0.18, 0.34, 0.62));

            var qAncUpg = upgradeQuadrantWellAndCollar(context, id + "upgQ2", qAncoraBase, 1, -1, -83.601 * degree,
                wellRIn, wellROut, zWellTop, zCollarTop);
            var qAncOut = buildAnchorWinchQuadrant(context, id + "winchPed", qAncUpg, wellROut, definition.useCompactWinchV2);
            nameAndColor(context, qAncOut, "02_Quadrante_Ancora", color(0.88, 0.45, 0.08));

            var qPlacaOut = upgradeQuadrantWellAndCollar(context, id + "upgQ3", qPlaca, -1, 1, 96.399 * degree,
                wellRIn, wellROut, zWellTop, zCollarTop);
            nameAndColor(context, qPlacaOut, "03_Quadrante_Placa", color(0.92, 0.50, 0.12));

            var qMotUpg = upgradeQuadrantWellAndCollar(context, id + "upgQ4", qMotorBase, -1, -1, -173.601 * degree,
                wellRIn, wellROut, zWellTop, zCollarTop);
            qMotorOut = buildMotorQuadrant(context, id + "motor", qMotUpg,
                xs, ys, servoFrame, definition.pipeBoreDia, pipeOD, spigotOD, zShoulder, zSpigotTop);
            nameAndColor(context, qMotorOut, "04_Quadrante_Motor", color(0.45, 0.58, 0.72));
        }

        // =========================================================================
        // 3. Printable Quick-Release Drive & Adjustable Servo Sled Parts
        // =========================================================================
        var gearsOut = buildGearsV2(context, id + "gears",
            xs, ys, xmEff, ymEff, zGearBot, definition.pipeBoreDia, spigotOD);
        nameAndColor(context, gearsOut.gear26, "05_Engrenagem_26T_V2", color(0.88, 0.70, 0.15));
        nameAndColor(context, gearsOut.gear52, "06_Engrenagem_52T_Servo", color(0.82, 0.62, 0.10));

        var sleeveOut = buildMotorSleeveCartridge(context, id + "sleeve",
            xs, ys, sleeveOD, definition.tubeBoreDia);
        nameAndColor(context, sleeveOut, "07_Camisa_Berco_Motor", color(0.95, 0.52, 0.14));

        var couplerOut = buildQuickCoupler(context, id + "coupler", xs, ys, definition.couplerClr);
        nameAndColor(context, couplerOut, "08_Trava_Engate_Rapido", color(0.16, 0.68, 0.42));

        var sledOut = buildServoSled(context, id + "sled", servoSledFrame);
        nameAndColor(context, sledOut, "09_Suporte_Servo_Ajustavel", color(0.14, 0.56, 0.85));

        // Low-friction printable TPU 90A wiper-lip seal ring (seated in lower groove Z = 34.15..36.05 mm)
        const sealRIn = sleeveOD / 2 - 1.3 * millimeter;
        const sealROut = definition.pipeBoreDia / 2 + definition.sealInterf;
        var sealOut = buildTpuSealRing(context, id + "seal10", xs, ys, 34.15 * millimeter, sealRIn, sealROut);
        nameAndColor(context, sealOut, "10_Vedante_TPU90A", color(0.05, 0.72, 0.72));

        if (definition.testIslandMode)
        {
            const p10B = servoFrame * vector(40.0 * millimeter, 62.0 * millimeter, 0.0 * millimeter);
            var sealLo = buildTpuSealRing(context, id + "seal10B",
                p10B[0], p10B[1], 0.0 * millimeter, sealRIn, sealROut - 0.10 * millimeter);
            nameAndColor(context, sealLo, "10B_Vedante_TPU90A_Folgado", color(0.10, 0.80, 0.76));

            const p10C = servoFrame * vector(10.0 * millimeter, 62.0 * millimeter, 0.0 * millimeter);
            var sealHi = buildTpuSealRing(context, id + "seal10C",
                p10C[0], p10C[1], 0.0 * millimeter, sealRIn, sealROut + 0.10 * millimeter);
            nameAndColor(context, sealHi, "10C_Vedante_TPU90A_Justo", color(0.02, 0.56, 0.68));
        }

        // =========================================================================
        // 3C. Explicit Named Mate Connectors for Assembly Testing (Slider / Revolute)
        // =========================================================================
        const uDir = vector(cos(gearAng), sin(gearAng), 0);
        const vDir = vector(-sin(gearAng), cos(gearAng), 0);
        const xDir = vector(1, 0, 0);
        const yDir = vector(0, 1, 0);
        const zDir = vector(0, 0, 1);

        addNamedMC(context, id + "mcBaseRail",   qMotorOut,       coordSystem(vector(xm, ym, 63.5 * millimeter), vDir, uDir), "MC_Base_Rail");
        addNamedMC(context, id + "mcBaseColuna", qMotorOut,       coordSystem(vector(xs, ys, 82.0 * millimeter), xDir, zDir), "MC_Base_Coluna");
        addNamedMC(context, id + "mcTrenoRail",  sledOut,         coordSystem(vector(xmEff, ymEff, 63.5 * millimeter), vDir, uDir), "MC_Treno_Rail");
        addNamedMC(context, id + "mcTrenoServo", sledOut,         coordSystem(vector(xmEff, ymEff, 82.0 * millimeter), xDir, zDir), "MC_Treno_Servo");
        addNamedMC(context, id + "mcGear52",     gearsOut.gear52, coordSystem(vector(xmEff, ymEff, 82.0 * millimeter), xDir, zDir), "MC_Gear52_Eixo");
        addNamedMC(context, id + "mcGear26",     gearsOut.gear26, coordSystem(vector(xs, ys, 82.0 * millimeter), xDir, zDir), "MC_Gear26_Eixo");
        addNamedMC(context, id + "mcCamisaEixo", sleeveOut,       coordSystem(vector(xs, ys, 82.0 * millimeter), xDir, zDir), "MC_Camisa_Eixo");
        addNamedMC(context, id + "mcCamisaTrv",  sleeveOut,       coordSystem(vector(xs, ys, 105.5 * millimeter), xDir, yDir), "MC_Camisa_Trava");
        addNamedMC(context, id + "mcTravaSlide", couplerOut,      coordSystem(vector(xs, ys, 105.5 * millimeter), xDir, yDir), "MC_Trava_Slide");

        // =========================================================================
        // 4. Optional Reference Hardware (fit, clearance & screw access verification)
        // =========================================================================
        if (definition.includeReferenceHardware)
        {
            buildReferenceHardware(context, id + "ref", xs, ys, servoFrame, servoSledFrame,
                definition.meshOffset, definition.testIslandMode);
        }
    });

/* -------------------------------------------------------------------------
 * Utility Helpers
 * ------------------------------------------------------------------------- */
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

function addNamedMC(context is Context, id is Id, ownerQ is Query, cs is CoordSystem, mcName is string)
{
    opMateConnector(context, id, {
        "coordSystem" : cs,
        "owner" : qNthElement(qBodyType(ownerQ, BodyType.SOLID), 0)
    });
    setProperty(context, {
        "entities" : qCreatedBy(id, EntityType.BODY),
        "propertyType" : PropertyType.NAME,
        "value" : mcName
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

function makePillZ(context is Context, id is Id,
                   cx is ValueWithUnits, cy is ValueWithUnits,
                   lengthX is ValueWithUnits, widthY is ValueWithUnits,
                   zMin is ValueWithUnits, zMax is ValueWithUnits) returns Query
{
    const r = widthY / 2;
    const dx = lengthX / 2 - r;
    fCuboid(context, id + "box", {
        "corner1" : vector(cx - dx, cy - r, zMin),
        "corner2" : vector(cx + dx, cy + r, zMax)
    });
    fCylinder(context, id + "cL", {
        "bottomCenter" : vector(cx - dx, cy, zMin),
        "topCenter" : vector(cx - dx, cy, zMax),
        "radius" : r
    });
    fCylinder(context, id + "cR", {
        "bottomCenter" : vector(cx + dx, cy, zMin),
        "topCenter" : vector(cx + dx, cy, zMax),
        "radius" : r
    });
    return doUnion(context, id + "u", [
        qCreatedBy(id + "box", EntityType.BODY),
        qCreatedBy(id + "cL", EntityType.BODY),
        qCreatedBy(id + "cR", EntityType.BODY)
    ]);
}

function makeExtrudedYZProfile(context is Context, id is Id,
                               uMin is ValueWithUnits, uMax is ValueWithUnits,
                               ptsYZ is array) returns Query
{
    // Sketch plane at X = uMin, normal = +X (+u), sketchX = +Y (+v), sketchY = +Z (+z)
    var skPlane = plane(vector(uMin, 0 * millimeter, 0 * millimeter), vector(1, 0, 0), vector(0, 1, 0));
    var sk = newSketchOnPlane(context, id + "sk", { "sketchPlane" : skPlane });
    skPolyline(sk, "poly", { "points" : ptsYZ });
    skSolve(sk);
    opExtrude(context, id + "ext", {
        "entities" : qSketchRegion(id + "sk"),
        "direction" : vector(1, 0, 0),
        "endBound" : BoundingType.BLIND,
        "endDepth" : uMax - uMin
    });
    opDeleteBodies(context, id + "delSk", {
        "entities" : qCreatedBy(id + "sk", EntityType.BODY)
    });
    return qCreatedBy(id + "ext", EntityType.BODY);
}

function buildTpuSealRing(context is Context, id is Id,
                          cx is ValueWithUnits, cy is ValueWithUnits,
                          zBot is ValueWithUnits,
                          rIn is ValueWithUnits, rOut is ValueWithUnits) returns Query
{
    const z0 = zBot / millimeter;
    const ri = rIn / millimeter;
    const ro = rOut / millimeter;
    var rb = ro - 0.70;
    if (rb < ri + 0.60)
    {
        rb = ri + 0.60;
    }

    var sk = newSketchOnPlane(context, id + "sk", {
        "sketchPlane" : plane(vector(cx, cy, 0 * millimeter), vector(0, -1, 0), vector(1, 0, 0))
    });
    skPolyline(sk, "poly", {
        "points" : [
            vector(ri, z0) * millimeter,
            vector(rb, z0) * millimeter,
            vector(ro, z0 + 0.70) * millimeter,
            vector(ro, z0 + 1.20) * millimeter,
            vector(rb, z0 + 1.90) * millimeter,
            vector(ri, z0 + 1.90) * millimeter,
            vector(ri, z0) * millimeter
        ]
    });
    skSolve(sk);
    opRevolve(context, id + "rev", {
        "entities" : qSketchRegion(id + "sk"),
        "axis" : line(vector(cx, cy, 0 * millimeter), vector(0, 0, 1)),
        "angleForward" : 360 * degree
    });
    opDeleteBodies(context, id + "delSk", {
        "entities" : qCreatedBy(id + "sk", EntityType.BODY)
    });
    return qCreatedBy(id + "rev", EntityType.BODY);
}

function getServoFrame(xm is ValueWithUnits, ym is ValueWithUnits, gearAng is ValueWithUnits) returns Transform
{
    const zAxis = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));
    return transform(vector(xm, ym, 0 * millimeter)) * rotationAround(zAxis, gearAng);
}

function getElectronicsBoxTransform() returns Transform
{
    const zAxis = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));
    const yAxis = line(vector(0, 0, 0) * millimeter, vector(0, 1, 0));
    const rCenter = 146.0 * millimeter;
    const radAngle = 45 * degree;
    const zBedCenter = 56.0 * millimeter;
    const boxPos = vector(rCenter * cos(radAngle), rCenter * sin(radAngle), zBedCenter);
    // Align local +X along radial outward (45 deg, Q1 dark blue), local +Y tangential, and tilt -18 deg
    // around local +Y so outer (+X) rear is raised relative to inner (-X) front for easy hatch access
    return transform(boxPos) * rotationAround(zAxis, radAngle) * rotationAround(yAxis, -18 * degree);
}

/* -------------------------------------------------------------------------
 * 1C. Shared Quadrant Upgrade: Enlarged/Raised Central Well + Continuous 32.7-deg Hull Slope to Collar
 * Continues the exact original upper hull slope (dR/dZ = -1.557349, 32.7 deg) all the way to the collar
 * (R_in = 110.0 @ Z = 196.06 mm, R_out = 113.0 @ Z = 197.70 mm), eliminating 100% of the flat inner ceiling
 * overhang (0% printer supports!) while keeping total quadrant height unchanged at Z = 207.0 mm (208.35 mm)!
 * ------------------------------------------------------------------------- */
function upgradeQuadrantWellAndCollar(context is Context, id is Id, qBody is Query,
                                      xSign is number, ySign is number, bossAngle is ValueWithUnits,
                                      wellRIn is ValueWithUnits, wellROut is ValueWithUnits,
                                      zWellTop is ValueWithUnits, zCollarTop is ValueWithUnits) returns Query
{
    const zAxis   = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));
    const xzPlane = plane(vector(0, 0, 0) * millimeter, vector(0, -1, 0), vector(1, 0, 0));

    const x0 = xSign > 0 ? 0.0 * millimeter : -180.0 * millimeter;
    const x1 = xSign > 0 ? 180.0 * millimeter : 0.0 * millimeter;
    const y0 = ySign > 0 ? 0.0 * millimeter : -180.0 * millimeter;
    const y1 = ySign > 0 ? 180.0 * millimeter : 0.0 * millimeter;

    const lift = zCollarTop - 187.0 * millimeter; // 20.0 mm default -> Z_collar = 207 mm

    // Exact analytical equations of original upper cones from "quadrantes boia" (halfAngle = 57.2948 deg -> tan = 1.557349)
    // Guarantees 0.000 mm coplanar merge with zero steps, seams, or slivers!
    const slopeRate  = 1.557349;
    const zInCollar  = (122.7643 + (224.1426 - 110.0) / slopeRate) * millimeter; // 196.0572 mm (R_in = 110.0)
    const zOutCollar = (124.4276 + (227.1048 - 113.0) / slopeRate) * millimeter; // 197.6962 mm (R_out = 113.0)
    // Exact asymmetric bulkhead thicknesses per quadrant (from original Q1: Y=3.0 mm, X=2.0 mm, rotated 90 deg per quad)
    const tY = (xSign * ySign > 0) ? 3.0 * millimeter : 2.0 * millimeter;
    const tX = (xSign * ySign > 0) ? 2.0 * millimeter : 3.0 * millimeter;

    // 1. Cut away the old Ø104/110 well wall & old M3 boss (everything inside R = wellRIn)
    var initCuts = [];
    fCylinder(context, id + "cutOldWell", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, -2.0 * millimeter),
        "topCenter"    : vector(0 * millimeter, 0 * millimeter, max(106.0 * millimeter, zWellTop + 5.0 * millimeter)),
        "radius"       : wellRIn
    });
    initCuts = append(initCuts, qCreatedBy(id + "cutOldWell", EntityType.BODY));

    // When lift > 0, cleanly remove the old flat roof (Z=162..165) & old low collar (Z=162..187) inside the exact inner cone
    if (lift > 0.05 * millimeter)
    {
        const zCutBot = 161.98 * millimeter;
        const rInBot  = (224.1426 - slopeRate * (161.98 - 122.7643)) * millimeter; // 163.0700 mm

        var skCutRoof = newSketchOnPlane(context, id + "skCutRoof", { "sketchPlane" : xzPlane });
        skPolyline(skCutRoof, "cr", {
            "points" : [
                vector(108.0 * millimeter, zCutBot),
                vector(rInBot,             zCutBot),
                vector(110.0 * millimeter, zInCollar),
                vector(108.0 * millimeter, zInCollar),
                vector(108.0 * millimeter, zCutBot)
            ]
        });
        skSolve(skCutRoof);
        opRevolve(context, id + "revCutRoof", {
            "entities" : qSketchRegion(id + "skCutRoof"),
            "axis" : zAxis,
            "angleForward" : 360 * degree
        });
        opDeleteBodies(context, id + "delSkCutRoof", { "entities" : qCreatedBy(id + "skCutRoof", EntityType.BODY) });
        initCuts = append(initCuts, qCreatedBy(id + "revCutRoof", EntityType.BODY));
    }

    var qCut = doSubtract(context, id + "subOldWell", qBody, initCuts);

    // 2. Build 90-deg quadrant sector of new well tube (R = wellRIn..wellROut, Z = 0..zWellTop)
    fCylinder(context, id + "wOut", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, 0.0 * millimeter),
        "topCenter"    : vector(0 * millimeter, 0 * millimeter, zWellTop),
        "radius"       : wellROut
    });
    fCylinder(context, id + "wIn", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, -1.0 * millimeter),
        "topCenter"    : vector(0 * millimeter, 0 * millimeter, zWellTop + 1.0 * millimeter),
        "radius"       : wellRIn
    });
    var wellRing = doSubtract(context, id + "wRing",
        qCreatedBy(id + "wOut", EntityType.BODY),
        [qCreatedBy(id + "wIn", EntityType.BODY)]);

    fCuboid(context, id + "wMask", {
        "corner1" : vector(x0, y0, -2.0 * millimeter),
        "corner2" : vector(x1, y1, zWellTop + 2.0 * millimeter)
    });
    opBoolean(context, id + "wSector", {
        "operationType" : BooleanOperationType.INTERSECTION,
        "tools" : qUnion([wellRing, qCreatedBy(id + "wMask", EntityType.BODY)])
    });
    var qWellSector = qUnion([wellRing, qCreatedBy(id + "wSector", EntityType.BODY)]);

    // 3. New M3 well-lid mounting boss at R = wellROut + 4.0 mm (74.0 mm for Ø134 well), angle = bossAngle
    const rBoss = wellROut + 4.0 * millimeter;
    const bx = rBoss * cos(bossAngle);
    const by = rBoss * sin(bossAngle);
    fCylinder(context, id + "bossCyl", {
        "bottomCenter" : vector(bx, by, 2.0 * millimeter),
        "topCenter"    : vector(bx, by, zWellTop),
        "radius"       : 5.5 * millimeter
    });
    const dirB = vector(cos(bossAngle), sin(bossAngle), 0);
    const nB   = vector(sin(bossAngle), -cos(bossAngle), 0);
    const plB  = plane(vector(0, 0, 0) * millimeter - 5.5 * millimeter * nB, nB, dirB);
    var skB = newSketchOnPlane(context, id + "skB", { "sketchPlane" : plB });
    skPolyline(skB, "br", {
        "points" : [
            vector(wellRIn + 1.0 * millimeter, 2.0 * millimeter),
            vector(rBoss,                      2.0 * millimeter),
            vector(rBoss,                      zWellTop),
            vector(wellRIn + 1.0 * millimeter, zWellTop),
            vector(wellRIn + 1.0 * millimeter, 2.0 * millimeter)
        ]
    });
    skSolve(skB);
    opExtrude(context, id + "extB", {
        "entities" : qSketchRegion(id + "skB"),
        "direction" : nB,
        "endBound" : BoundingType.BLIND,
        "endDepth" : 11.0 * millimeter
    });
    opDeleteBodies(context, id + "delSkB", { "entities" : qCreatedBy(id + "skB", EntityType.BODY) });

    var addList = [qCut, qWellSector, qCreatedBy(id + "bossCyl", EntityType.BODY), qCreatedBy(id + "extB", EntityType.BODY)];

    // 4. Continuous 32.7-deg upper hull slope all the way to the collar (0.000 mm flat overhang -> 0% supports!)
    //    + vertical collar (R=110..113, Z=196.06/197.70..207.0) + exact-thickness (3.0 / 2.0 mm) seam closure webs!
    if (lift > 0.05 * millimeter)
    {
        const rOutBase = (227.1048 - slopeRate * (162.5 - 124.4276)) * millimeter; // 167.8128 mm @ Z=162.5
        const rInBase  = (224.1426 - slopeRate * (159.5 - 122.7643)) * millimeter; // 166.9323 mm @ Z=159.5

        var skTop = newSketchOnPlane(context, id + "skTop", { "sketchPlane" : xzPlane });
        skPolyline(skTop, "topShell", {
            "points" : [
                vector(rInBase,            159.5 * millimeter),
                vector(rOutBase,           162.5 * millimeter),
                vector(113.0 * millimeter, zOutCollar),
                vector(113.0 * millimeter, zCollarTop),
                vector(110.0 * millimeter, zCollarTop),
                vector(110.0 * millimeter, zInCollar),
                vector(rInBase,            159.5 * millimeter)
            ]
        });
        skSolve(skTop);
        opRevolve(context, id + "revTop", {
            "entities" : qSketchRegion(id + "skTop"),
            "axis" : zAxis,
            "angleForward" : 360 * degree
        });
        opDeleteBodies(context, id + "delSkTop", { "entities" : qCreatedBy(id + "skTop", EntityType.BODY) });

        fCuboid(context, id + "tMask", {
            "corner1" : vector(x0, y0, 158.0 * millimeter),
            "corner2" : vector(x1, y1, zCollarTop + 2.0 * millimeter)
        });
        opBoolean(context, id + "tSector", {
            "operationType" : BooleanOperationType.INTERSECTION,
            "tools" : qUnion([qCreatedBy(id + "revTop", EntityType.BODY), qCreatedBy(id + "tMask", EntityType.BODY)])
        });
        addList = append(addList, qUnion([qCreatedBy(id + "revTop", EntityType.BODY), qCreatedBy(id + "tSector", EntityType.BODY)]));

        // Exact-thickness seam closure webs: flush with R=110.000 collar inner wall & buried mid-wall inside cone (zero protruding edge!)
        const zSeamBot = 160.0 * millimeter;
        const zMidTop  = 0.5 * (zInCollar + zOutCollar); // 196.877 mm dead-center of collar/cone junction
        const rMidBot  = 0.5 * ((224.1426 - slopeRate * (160.0 - 122.7643)) + (227.1048 - slopeRate * (160.0 - 124.4276))) * millimeter;
        const seamPts = [
            vector(110.0 * millimeter, zSeamBot),
            vector(rMidBot,            zSeamBot),
            vector(111.5 * millimeter, zMidTop),
            vector(110.0 * millimeter, zInCollar),
            vector(110.0 * millimeter, zSeamBot)
        ];

        // Web along Y = 0 (exact thickness tY = 3.0 mm in Q1/Q4, 2.0 mm in Q2/Q3)
        const yDirX = vector(xSign, 0, 0);
        const yNorm = vector(0, -xSign, 0);
        const yStart = (ySign > 0) ? 0.0 * millimeter : -tY;
        const plSeamY = plane(vector(0 * millimeter, yStart, 0 * millimeter), yNorm, yDirX);
        var skSy = newSketchOnPlane(context, id + "skSy", { "sketchPlane" : plSeamY });
        skPolyline(skSy, "sy", { "points" : seamPts });
        skSolve(skSy);
        opExtrude(context, id + "extSy", {
            "entities" : qSketchRegion(id + "skSy"),
            "direction" : vector(0, 1, 0),
            "endBound" : BoundingType.BLIND,
            "endDepth" : tY
        });
        opDeleteBodies(context, id + "delSkSy", { "entities" : qCreatedBy(id + "skSy", EntityType.BODY) });
        addList = append(addList, qCreatedBy(id + "extSy", EntityType.BODY));

        // Web along X = 0 (exact thickness tX = 2.0 mm in Q1/Q4, 3.0 mm in Q2/Q3)
        const xDirY = vector(0, ySign, 0);
        const xNorm = vector(ySign, 0, 0);
        const xStart = (xSign > 0) ? 0.0 * millimeter : -tX;
        const plSeamX = plane(vector(xStart, 0 * millimeter, 0 * millimeter), xNorm, xDirY);
        var skSx = newSketchOnPlane(context, id + "skSx", { "sketchPlane" : plSeamX });
        skPolyline(skSx, "sx", { "points" : seamPts });
        skSolve(skSx);
        opExtrude(context, id + "extSx", {
            "entities" : qSketchRegion(id + "skSx"),
            "direction" : vector(1, 0, 0),
            "endBound" : BoundingType.BLIND,
            "endDepth" : tX
        });
        opDeleteBodies(context, id + "delSkSx", { "entities" : qCreatedBy(id + "skSx", EntityType.BODY) });
        addList = append(addList, qCreatedBy(id + "extSx", EntityType.BODY));

        // Plug old inner M4 seam bolt hole at (R=156.977, Z=146.113) before extending cutout slope
        // (exact bulkhead thickness -> 100% coplanar with bulkhead faces; relocated cleanly higher in the 20 mm band below)
        if (lift >= 8.0 * millimeter)
        {
            fCylinder(context, id + "plugOldY", {
                "bottomCenter" : vector(xSign * 156.977 * millimeter, yStart,      146.113 * millimeter),
                "topCenter"    : vector(xSign * 156.977 * millimeter, yStart + tY, 146.113 * millimeter),
                "radius"       : 2.40 * millimeter
            });
            fCylinder(context, id + "plugOldX", {
                "bottomCenter" : vector(xStart,      ySign * 156.977 * millimeter, 146.113 * millimeter),
                "topCenter"    : vector(xStart + tX, ySign * 156.977 * millimeter, 146.113 * millimeter),
                "radius"       : 2.40 * millimeter
            });
            addList = append(addList, qCreatedBy(id + "plugOldY", EntityType.BODY));
            addList = append(addList, qCreatedBy(id + "plugOldX", EntityType.BODY));
        }
    }

    var merged = doUnion(context, id + "upgU", addList);

    // 5. Drill clean Ø 3.0 mm M3 mounting bore (25 mm deep) in the new boss + clear well bore
    //    + continue bulkhead lower cutout slope (32.7 deg, exact 20.0 mm band) straight to R=110 collar
    //    + drill relocated Ø 4.0 mm M4 seam bolt hole dead-center in the upper 20.0 mm sloped band
    fCylinder(context, id + "bossHole", {
        "bottomCenter" : vector(bx, by, zWellTop - 25.0 * millimeter),
        "topCenter"    : vector(bx, by, zWellTop + 2.0 * millimeter),
        "radius"       : 1.50 * millimeter
    });
    fCylinder(context, id + "cleanWell", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, -2.0 * millimeter),
        "topCenter"    : vector(0 * millimeter, 0 * millimeter, zWellTop + 2.0 * millimeter),
        "radius"       : wellRIn
    });
    var finalCuts = [
        qCreatedBy(id + "bossHole", EntityType.BODY),
        qCreatedBy(id + "cleanWell", EntityType.BODY)
    ];

    if (lift >= 8.0 * millimeter)
    {
        const normLen = sqrt(1.0 + slopeRate * slopeRate);
        const cHullIn = 224.1426 + slopeRate * 122.7643;
        const cCut    = cHullIn - 20.0 * normLen; // Exact 20.000 mm parallel offset from inner hull cone (matches original cutout!)
        const cMid    = cHullIn - 10.0 * normLen; // Exact 10.000 mm centerline of 20.0 mm sloped bulkhead band

        const rCutBot = 162.0;
        const zCutBot = (cCut - rCutBot) / slopeRate; // 138.899 mm (coplanar with original (161.843, 139.000) slope)
        const rCutTop = 108.0;
        const zCutTopRaw = (cCut - rCutTop) / slopeRate; // 173.573 mm (hits R=110.0 at Z=172.289 mm -> 23.77 mm web under Z=196.06 cone!)
        const zRoofCap = (zInCollar / millimeter) - 7.5;
        var cutPts = [];
        if (zCutTopRaw <= zRoofCap)
        {
            cutPts = [
                vector(rCutBot, zCutBot) * millimeter,
                vector(rCutTop, zCutTopRaw) * millimeter,
                vector(rCutTop, 137.0) * millimeter,
                vector(rCutBot, 137.0) * millimeter,
                vector(rCutBot, zCutBot) * millimeter
            ];
        }
        else
        {
            const rCap = cCut - slopeRate * zRoofCap;
            cutPts = [
                vector(rCutBot, zCutBot) * millimeter,
                vector(rCap,    zRoofCap) * millimeter,
                vector(rCutTop, zRoofCap) * millimeter,
                vector(rCutTop, 137.0) * millimeter,
                vector(rCutBot, 137.0) * millimeter,
                vector(rCutBot, zCutBot) * millimeter
            ];
        }

        const yDirX  = vector(xSign, 0, 0);
        const yNorm  = vector(0, -xSign, 0);
        const yStart = (ySign > 0) ? 0.0 * millimeter : -tY;
        const plCutY = plane(vector(0 * millimeter, yStart - 1.0 * millimeter, 0 * millimeter), yNorm, yDirX);
        var skCutY = newSketchOnPlane(context, id + "skCutY", { "sketchPlane" : plCutY });
        skPolyline(skCutY, "cy", { "points" : cutPts });
        skSolve(skCutY);
        opExtrude(context, id + "extCutY", {
            "entities" : qSketchRegion(id + "skCutY"),
            "direction" : vector(0, 1, 0),
            "endBound" : BoundingType.BLIND,
            "endDepth" : tY + 2.0 * millimeter
        });
        opDeleteBodies(context, id + "delSkCutY", { "entities" : qCreatedBy(id + "skCutY", EntityType.BODY) });
        finalCuts = append(finalCuts, qCreatedBy(id + "extCutY", EntityType.BODY));

        const xDirY  = vector(0, ySign, 0);
        const xNorm  = vector(ySign, 0, 0);
        const xStart = (xSign > 0) ? 0.0 * millimeter : -tX;
        const plCutX = plane(vector(xStart - 1.0 * millimeter, 0 * millimeter, 0 * millimeter), xNorm, xDirY);
        var skCutX = newSketchOnPlane(context, id + "skCutX", { "sketchPlane" : plCutX });
        skPolyline(skCutX, "cx", { "points" : cutPts });
        skSolve(skCutX);
        opExtrude(context, id + "extCutX", {
            "entities" : qSketchRegion(id + "skCutX"),
            "direction" : vector(1, 0, 0),
            "endBound" : BoundingType.BLIND,
            "endDepth" : tX + 2.0 * millimeter
        });
        opDeleteBodies(context, id + "delSkCutX", { "entities" : qCreatedBy(id + "skCutX", EntityType.BODY) });
        finalCuts = append(finalCuts, qCreatedBy(id + "extCutX", EntityType.BODY));

        // Relocated Ø 4.0 mm M4 seam bolt hole centered in the 20.0 mm sloped band near upper shoulder
        // (R=136.000, Z=167.479) -> 8.0 mm solid wall to cutout & inner hull, concentric across all 4 quadrants!
        const rHoleNew = 136.000 * millimeter;
        const zHoleNew = ((cMid - 136.000) / slopeRate) * millimeter;

        fCylinder(context, id + "newM4Y", {
            "bottomCenter" : vector(xSign * rHoleNew, yStart - 1.5 * millimeter,      zHoleNew),
            "topCenter"    : vector(xSign * rHoleNew, yStart + tY + 1.5 * millimeter, zHoleNew),
            "radius"       : 2.00 * millimeter
        });
        fCylinder(context, id + "newM4X", {
            "bottomCenter" : vector(xStart - 1.5 * millimeter,      ySign * rHoleNew, zHoleNew),
            "topCenter"    : vector(xStart + tX + 1.5 * millimeter, ySign * rHoleNew, zHoleNew),
            "radius"       : 2.00 * millimeter
        });
        finalCuts = append(finalCuts, qCreatedBy(id + "newM4Y", EntityType.BODY));
        finalCuts = append(finalCuts, qCreatedBy(id + "newM4X", EntityType.BODY));
    }

    return doSubtract(context, id + "upgFinal", merged, finalCuts);
}

/* -------------------------------------------------------------------------
 * 1D. Quadrante da Ancora (+X, -Y): Compact Winch V2 Captive Dovetail Rail (default)
 *     or Legacy well winch <1> Relocated Pads (+10, -10 mm)
 *
 * Compact Winch V2 Rail (useCompactWinchV2 = true):
 *   - Aligned along exact -35.0 deg pulley azimuth (0 deg fleet angle!)
 *   - Low-profile floor plinth (u = 79..181.5, v = -41.5..+41.5, Z = 2..14 mm)
 *   - Rear 45.5 mm captive 22.6-deg self-supporting dovetail curbs (u = 132..178, Z = 14..21.5) + rear stop
 *   - 2x front vertical M3 self-tapping bores at (u = 85.0, v = +/-20.0 -> R = 87.3 mm, +17.7 mm inside Ø210 hatch!)
 *   - Zero hidden outer screws, 0% supports!
 * ------------------------------------------------------------------------- */
function buildAnchorWinchQuadrant(context is Context, id is Id, qAncora is Query,
                                  wellROut is ValueWithUnits, useCompactWinchV2 is boolean) returns Query
{
    const zAxis = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));
    const winchAng = -35.0 * degree; // Exact pulley plane azimuth

    if (useCompactWinchV2)
    {
        const winchLift = 25.0 * millimeter; // Raises winch Z_base 14 -> 39 mm for generous rope clearance over Well_Lid_V2
        const winchBack = 35.0 * millimeter; // Shifts winch +35 mm outward so front clears R=70 well during dovetail slide-out

        // Floor plinth (u = 114..216.5, v = -41.5..+41.5, Z = 2..39 mm)
        fCuboid(context, id + "rPlinth", {
            "corner1" : vector(79.0 * millimeter + winchBack, -41.5 * millimeter,  2.0 * millimeter),
            "corner2" : vector(181.5 * millimeter + winchBack, 41.5 * millimeter, 14.0 * millimeter + winchLift)
        });
        // Rear 36 mm captive 22.6-deg self-supporting dovetail curbs (0.30 mm/side slip clearance; +8 mm clear of well at slide-out)
        var rCurbP = makeExtrudedYZProfile(context, id + "rCurbP", 142.0 * millimeter + winchBack, 178.0 * millimeter + winchBack, [
            vector(37.9 * millimeter, 13.5 * millimeter + winchLift),
            vector(41.5 * millimeter, 13.5 * millimeter + winchLift),
            vector(41.5 * millimeter, 21.5 * millimeter + winchLift),
            vector(35.3 * millimeter, 21.5 * millimeter + winchLift),
            vector(35.3 * millimeter, 20.2 * millimeter + winchLift),
            vector(37.9 * millimeter, 14.0 * millimeter + winchLift),
            vector(37.9 * millimeter, 13.5 * millimeter + winchLift)
        ]);
        var rCurbN = makeExtrudedYZProfile(context, id + "rCurbN", 142.0 * millimeter + winchBack, 178.0 * millimeter + winchBack, [
            vector(-41.5 * millimeter, 13.5 * millimeter + winchLift),
            vector(-37.9 * millimeter, 13.5 * millimeter + winchLift),
            vector(-37.9 * millimeter, 14.0 * millimeter + winchLift),
            vector(-35.3 * millimeter, 20.2 * millimeter + winchLift),
            vector(-35.3 * millimeter, 21.5 * millimeter + winchLift),
            vector(-41.5 * millimeter, 21.5 * millimeter + winchLift),
            vector(-41.5 * millimeter, 13.5 * millimeter + winchLift)
        ]);
        // Rear end-stop wall (seats winch dead-solid at exact u_sp = 149.0 mm)
        fCuboid(context, id + "rStop", {
            "corner1" : vector(177.2 * millimeter + winchBack, -41.5 * millimeter, 13.5 * millimeter + winchLift),
            "corner2" : vector(181.5 * millimeter + winchBack,  41.5 * millimeter, 21.5 * millimeter + winchLift)
        });
        var railBody = doUnion(context, id + "rAdd", [
            qCreatedBy(id + "rPlinth", EntityType.BODY), rCurbP, rCurbN, qCreatedBy(id + "rStop", EntityType.BODY)
        ]);
        // 2x front top-accessible M3 self-tapping clamping bores (u = 120.0, v = +/-20.0)
        var rHoles = [];
        const clampV = [-20.0 * millimeter, 20.0 * millimeter];
        for (var i = 0; i < 2; i += 1)
        {
            fCylinder(context, id + ("rCl" ~ i), {
                "bottomCenter" : vector(85.0 * millimeter + winchBack, clampV[i],  4.0 * millimeter + winchLift),
                "topCenter"    : vector(85.0 * millimeter + winchBack, clampV[i], 15.5 * millimeter + winchLift),
                "radius"       : 1.50 * millimeter
            });
            rHoles = append(rHoles, qCreatedBy(id + ("rCl" ~ i), EntityType.BODY));
        }
        var railCut = doSubtract(context, id + "rSub", railBody, rHoles);
        opTransform(context, id + "mvRail", {
            "bodies" : railCut,
            "transform" : rotationAround(zAxis, winchAng)
        });
        return doUnion(context, id + "mergeRail", [qAncora, railCut]);
    }

    // Legacy well winch <1> pads shifted (+10.0, -10.0, 0.0) mm
    const pIn  = vector( 71.73 * millimeter,  -61.32 * millimeter, 0 * millimeter);
    const pOut = vector(156.11 * millimeter, -120.46 * millimeter, 0 * millimeter);

    // 1. Inner support pad (32 x 56 mm at Z = 2..28 mm) + raised M3 step boss (20 x 22 mm at Z = 28..38 mm)
    fCuboid(context, id + "padIn", {
        "corner1" : vector(-16.0 * millimeter, -28.0 * millimeter, 2.0 * millimeter),
        "corner2" : vector( 16.0 * millimeter,  28.0 * millimeter, 28.0 * millimeter)
    });
    fCuboid(context, id + "stepIn", {
        "corner1" : vector(-10.0 * millimeter, -11.0 * millimeter, 27.0 * millimeter),
        "corner2" : vector( 10.0 * millimeter,  11.0 * millimeter, 38.0 * millimeter)
    });
    var innerBlock = doUnion(context, id + "inU", [
        qCreatedBy(id + "padIn", EntityType.BODY),
        qCreatedBy(id + "stepIn", EntityType.BODY)
    ]);
    opTransform(context, id + "mvIn", {
        "bodies" : innerBlock,
        "transform" : transform(pIn) * rotationAround(zAxis, winchAng)
    });

    // 2. Outer support pad (24 x 52 mm at Z = 2..28 mm), trimmed cleanly inside inner hull fillet R_hull_in(Z)
    fCuboid(context, id + "padOut", {
        "corner1" : vector(-12.0 * millimeter, -26.0 * millimeter, 2.0 * millimeter),
        "corner2" : vector( 12.0 * millimeter,  26.0 * millimeter, 28.0 * millimeter)
    });
    opTransform(context, id + "mvOut", {
        "bodies" : qCreatedBy(id + "padOut", EntityType.BODY),
        "transform" : transform(pOut) * rotationAround(zAxis, winchAng)
    });
    // Trim outer pad within inner buoy bottom fillet (R = 209.5 mm at Z = 2 -> R = 229.0 mm at Z = 24 -> 229 mm at Z = 29)
    fCone(context, id + "hullTrimBot", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, 1.5 * millimeter),
        "topCenter"    : vector(0 * millimeter, 0 * millimeter, 24.0 * millimeter),
        "bottomRadius" : 209.0 * millimeter,
        "topRadius"    : 229.5 * millimeter
    });
    fCylinder(context, id + "hullTrimTop", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, 23.5 * millimeter),
        "topCenter"    : vector(0 * millimeter, 0 * millimeter, 30.0 * millimeter),
        "radius"       : 229.5 * millimeter
    });
    var hullKeep = doUnion(context, id + "hkU", [
        qCreatedBy(id + "hullTrimBot", EntityType.BODY),
        qCreatedBy(id + "hullTrimTop", EntityType.BODY)
    ]);
    opBoolean(context, id + "trimOut", {
        "operationType" : BooleanOperationType.INTERSECTION,
        "tools" : qUnion([qCreatedBy(id + "padOut", EntityType.BODY), hullKeep])
    });
    var outerTrimmed = qUnion([qCreatedBy(id + "padOut", EntityType.BODY), qCreatedBy(id + "trimOut", EntityType.BODY)]);

    var merged = doUnion(context, id + "mergeWinch", [qAncora, innerBlock, outerTrimmed]);

    // 3. Drill exact Ø 3.0 mm M3 self-tapping mounting bores matching Part 2 <1>
    //    (hOut accepts a permanent captive M3x16 stainless locating stud before hull bonding)
    fCylinder(context, id + "hIn", {
        "bottomCenter" : vector(pIn[0], pIn[1], 18.0 * millimeter),
        "topCenter"    : vector(pIn[0], pIn[1], 40.0 * millimeter),
        "radius"       : 1.50 * millimeter
    });
    fCylinder(context, id + "hOut", {
        "bottomCenter" : vector(pOut[0], pOut[1], 8.0 * millimeter),
        "topCenter"    : vector(pOut[0], pOut[1], 30.0 * millimeter),
        "radius"       : 1.50 * millimeter
    });
    return doSubtract(context, id + "winchFinal", merged, [
        qCreatedBy(id + "hIn", EntityType.BODY),
        qCreatedBy(id + "hOut", EntityType.BODY)
    ]);
}

/* -------------------------------------------------------------------------
 * 2. Quadrante da Electronica (-X, +Y): Custom Cradle for Carrier_V1_Case_3D
 * ------------------------------------------------------------------------- */
function buildElectronicsQuadrant(context is Context, id is Id, qPlaca is Query,
                                  caseClear is ValueWithUnits) returns Query
{
    const caseSize = 107.6 * millimeter;
    const caseR = 4.5 * millimeter;
    const wall = 3.0 * millimeter;
    const innerHalf = caseSize / 2 + caseClear;
    const outerHalf = innerHalf + wall;
    const rIn = caseR + caseClear;
    const rOut = rIn + wall;

    // Cradle local Z levels (z_local = 0 is the tilted bed plane; pedestal extends down to buoy floor Z=2 mm)
    const zPedestalBot = -85.0 * millimeter;
    const zBedTop      = 0.0 * millimeter;
    const zWallTop     = 18.0 * millimeter;

    var outerBlock = makeRoundedBoxZ(context, id + "cradleOuter",
        -outerHalf, outerHalf, -outerHalf, outerHalf, zPedestalBot, zWallTop, rOut);

    var innerPocket = makeRoundedBoxZ(context, id + "cradlePocket",
        -innerHalf, innerHalf, -innerHalf, innerHalf, zBedTop, zWallTop + 2.0 * millimeter, rIn);

    // Finger grip cutouts on tangential sides (+Y / -Y in local frame)
    var fingerCut = makeRoundedBoxY(context, id + "fingerCut",
        -22.0 * millimeter, 22.0 * millimeter,
        -outerHalf - 2.0 * millimeter, outerHalf + 2.0 * millimeter,
        4.0 * millimeter, zWallTop + 4.0 * millimeter,
        3.0 * millimeter);

    // +X radial outer wall notch for 05_Gaveta_Bateria ergonomic pinch-pull tabs
    var drawerTabCut = makeRoundedBoxZ(context, id + "drawerTabCut",
        innerHalf - 1.0 * millimeter, outerHalf + 3.0 * millimeter,
        -7.5 * millimeter, 37.5 * millimeter,
        7.5 * millimeter, zWallTop + 2.0 * millimeter,
        2.5 * millimeter);

    // 2x Velcro strap pass-through tunnels beneath bed (along local X and local Y)
    fCuboid(context, id + "strapX", {
        "corner1" : vector(-outerHalf - 2.0 * millimeter, -11.0 * millimeter, -3.8 * millimeter),
        "corner2" : vector(outerHalf + 2.0 * millimeter, 11.0 * millimeter, -0.8 * millimeter)
    });
    fCuboid(context, id + "strapY", {
        "corner1" : vector(-11.0 * millimeter, -outerHalf - 2.0 * millimeter, -3.8 * millimeter),
        "corner2" : vector(11.0 * millimeter, outerHalf + 2.0 * millimeter, -0.8 * millimeter)
    });

    var cradle = doSubtract(context, id + "cradleCut", outerBlock, [
        innerPocket,
        fingerCut,
        drawerTabCut,
        qCreatedBy(id + "strapX", EntityType.BODY),
        qCreatedBy(id + "strapY", EntityType.BODY)
    ]);

    opTransform(context, id + "placeCradle", {
        "bodies" : cradle,
        "transform" : getElectronicsBoxTransform()
    });

    // Trim pedestal cleanly at buoy floor Z = 2.0 mm & cut vertical 45-deg arch tunnel (0% supports!)
    fCuboid(context, id + "floorTrim", {
        "corner1" : vector(-250.0 * millimeter, -250.0 * millimeter, -100.0 * millimeter),
        "corner2" : vector(250.0 * millimeter, 250.0 * millimeter, 2.0 * millimeter)
    });

    const rCenter = 146.0 * millimeter;
    const zAxis = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));
    const archXform = transform(vector(rCenter * cos(45 * degree), rCenter * sin(45 * degree), 0 * millimeter))
        * rotationAround(zAxis, 45 * degree);

    var skUnder = newSketchOnPlane(context, id + "skUnder", {
        "sketchPlane" : plane(vector(0 * millimeter, -outerHalf - 4.0 * millimeter, 0 * millimeter), vector(0, -1, 0), vector(1, 0, 0))
    });
    skPolyline(skUnder, "arch", {
        "points" : [
            vector(-30.0 * millimeter, 2.5 * millimeter),
            vector(-30.0 * millimeter, 12.0 * millimeter),
            vector(0.0 * millimeter, 42.0 * millimeter),
            vector(30.0 * millimeter, 12.0 * millimeter),
            vector(30.0 * millimeter, 2.5 * millimeter),
            vector(-30.0 * millimeter, 2.5 * millimeter)
        ]
    });
    skSolve(skUnder);
    opExtrude(context, id + "extUnder", {
        "entities" : qSketchRegion(id + "skUnder"),
        "direction" : vector(0, 1, 0),
        "endBound" : BoundingType.BLIND,
        "endDepth" : 2 * outerHalf + 8.0 * millimeter
    });
    var underArch = qCreatedBy(id + "extUnder", EntityType.BODY);
    opTransform(context, id + "placeArch", {
        "bodies" : underArch,
        "transform" : archXform
    });

    var cradleTrimmed = doSubtract(context, id + "trimCradle", cradle, [
        qCreatedBy(id + "floorTrim", EntityType.BODY),
        underArch
    ]);

    // Trim pedestal cleanly inside inner buoy hull envelope (bottom fillet + wall) so nothing protrudes outside
    fCone(context, id + "hkBot", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, 1.5 * millimeter),
        "topCenter"    : vector(0 * millimeter, 0 * millimeter, 24.0 * millimeter),
        "bottomRadius" : 208.5 * millimeter,
        "topRadius"    : 229.0 * millimeter
    });
    fCylinder(context, id + "hkMid", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, 23.5 * millimeter),
        "topCenter"    : vector(0 * millimeter, 0 * millimeter, 110.5 * millimeter),
        "radius"       : 229.5 * millimeter
    });
    var hullKeep = doUnion(context, id + "hkU", [
        qCreatedBy(id + "hkBot", EntityType.BODY),
        qCreatedBy(id + "hkMid", EntityType.BODY)
    ]);
    opBoolean(context, id + "hullTrim", {
        "operationType" : BooleanOperationType.INTERSECTION,
        "tools" : qUnion([cradleTrimmed, hullKeep])
    });
    var cradleFinal = qUnion([cradleTrimmed, qCreatedBy(id + "hullTrim", EntityType.BODY)]);

    return doUnion(context, id + "mergePlaca", [qPlaca, cradleFinal]);
}

/* -------------------------------------------------------------------------
 * 3. Quadrante do Motor/Leme (-X, -Y): Waterproof Standpipe + Guided Sliding Rail Base
 * ------------------------------------------------------------------------- */
function buildMotorQuadrant(context is Context, id is Id, qMotorBase is Query,
                            xs is ValueWithUnits, ys is ValueWithUnits,
                            servoFrame is Transform,
                            pipeBoreDia is ValueWithUnits, pipeOD is ValueWithUnits,
                            spigotOD is ValueWithUnits, zShoulder is ValueWithUnits,
                            zSpigotTop is ValueWithUnits) returns Query
{
    var addParts = [qMotorBase];

    // 1. Reinforced bottom boss (Z = 0..39.0 mm, Ø80 mm) with smooth 5 mm top fillet
    fCylinder(context, id + "botBoss", {
        "bottomCenter" : vector(xs, ys, 0.0 * millimeter),
        "topCenter" : vector(xs, ys, 39.0 * millimeter),
        "radius" : 40.0 * millimeter
    });
    opFillet(context, id + "botBossFil", {
        "entities" : qClosestTo(qCreatedBy(id + "botBoss", EntityType.EDGE), vector(xs + 40.0 * millimeter, ys, 39.0 * millimeter)),
        "radius" : 5.0 * millimeter
    });
    addParts = append(addParts, qCreatedBy(id + "botBoss", EntityType.BODY));

    // 2. Waterproof monolithic standpipe: Ø34 mm column (Z=20..77) + Ø28.6 mm upper centering spigot (Z=76..82)
    fCylinder(context, id + "pipeLower", {
        "bottomCenter" : vector(xs, ys, 20.0 * millimeter),
        "topCenter" : vector(xs, ys, zShoulder),
        "radius" : pipeOD / 2
    });
    addParts = append(addParts, qCreatedBy(id + "pipeLower", EntityType.BODY));

    fCylinder(context, id + "pipeSpigot", {
        "bottomCenter" : vector(xs, ys, zShoulder - 1.0 * millimeter),
        "topCenter" : vector(xs, ys, zSpigotTop),
        "radius" : spigotOD / 2
    });
    addParts = append(addParts, qCreatedBy(id + "pipeSpigot", EntityType.BODY));

    // 4 tapered radial gusset ribs stiffening the standpipe onto the Ø80 mm boss (Z = 30..58 mm, smooth 48-deg slope)
    const gussetAngles = [0 * degree, 90 * degree, 180 * degree, 270 * degree];
    const zAxisShaft = line(vector(xs, ys, 0 * millimeter), vector(0, 0, 1));
    const plGus = plane(vector(xs, ys - 1.75 * millimeter, 0 * millimeter), vector(0, -1, 0), vector(1, 0, 0));
    var skGus = newSketchOnPlane(context, id + "skGus", { "sketchPlane" : plGus });
    skPolyline(skGus, "gPoly", {
        "points" : [
            vector(15.0, 30.0) * millimeter,
            vector(34.0, 30.0) * millimeter,
            vector(34.0, 39.0) * millimeter,
            vector(17.0, 58.0) * millimeter,
            vector(15.0, 58.0) * millimeter,
            vector(15.0, 30.0) * millimeter
        ]
    });
    skSolve(skGus);
    opExtrude(context, id + "gus0", {
        "entities" : qSketchRegion(id + "skGus"),
        "direction" : vector(0, 1, 0),
        "endBound" : BoundingType.BLIND,
        "endDepth" : 3.5 * millimeter
    });
    opDeleteBodies(context, id + "delSkGus", { "entities" : qCreatedBy(id + "skGus", EntityType.BODY) });
    var gBase = qCreatedBy(id + "gus0", EntityType.BODY);
    opPattern(context, id + "gusPat", {
        "entities" : gBase,
        "transforms" : [
            rotationAround(zAxisShaft, gussetAngles[1]),
            rotationAround(zAxisShaft, gussetAngles[2]),
            rotationAround(zAxisShaft, gussetAngles[3])
        ],
        "instanceNames" : ["g1", "g2", "g3"]
    });
    addParts = append(addParts, gBase);
    addParts = append(addParts, qCreatedBy(id + "gusPat", EntityType.BODY));

    // 3. Dual-Dovetail Sliding Rail Base + Open-Sky +u Clamping & Jacking Pedestal (R = 5 mm softened corners)
    const zBed = 63.5 * millimeter;

    // 3a. +v rail tower (v = +10.8..+25.5, u = -18.5..+22.0, R=5 mm corners) + chamfered 22.6 deg captive dovetail curb
    var towP = makeRoundedBoxZ(context, id + "towP",
        -18.5 * millimeter, 22.0 * millimeter,
        10.8 * millimeter, 25.5 * millimeter,
        2.0 * millimeter, zBed,
        5.0 * millimeter);
    var curbPRaw = makeExtrudedYZProfile(context, id + "curbP", -18.5 * millimeter, 22.0 * millimeter, [
        vector(22.0, 62.5) * millimeter,
        vector(25.5, 62.5) * millimeter,
        vector(25.5, 68.5) * millimeter,
        vector(23.0, 71.0) * millimeter,
        vector(19.5, 71.0) * millimeter,
        vector(19.5, 69.8) * millimeter,
        vector(22.0, 63.8) * millimeter,
        vector(22.0, 62.5) * millimeter
    ]);
    var curbPMask = makeRoundedBoxZ(context, id + "curbPMask",
        -18.5 * millimeter, 22.0 * millimeter,
        10.8 * millimeter, 25.5 * millimeter,
        62.0 * millimeter, 72.0 * millimeter,
        5.0 * millimeter);
    opBoolean(context, id + "curbPTrim", {
        "operationType" : BooleanOperationType.INTERSECTION,
        "tools" : qUnion([curbPRaw, curbPMask])
    });
    var curbP = qUnion([curbPRaw, qCreatedBy(id + "curbPTrim", EntityType.BODY)]);

    // 3b. -v rail tower (v = -45.5..-31.5, u = -18.5..+22.0, R=5 mm corners) + chamfered 22.6 deg captive dovetail curb
    var towN = makeRoundedBoxZ(context, id + "towN",
        -18.5 * millimeter, 22.0 * millimeter,
        -45.5 * millimeter, -31.5 * millimeter,
        2.0 * millimeter, zBed,
        5.0 * millimeter);
    var curbNRaw = makeExtrudedYZProfile(context, id + "curbN", -18.5 * millimeter, 22.0 * millimeter, [
        vector(-45.5, 62.5) * millimeter,
        vector(-42.0, 62.5) * millimeter,
        vector(-42.0, 63.8) * millimeter,
        vector(-39.5, 69.8) * millimeter,
        vector(-39.5, 71.0) * millimeter,
        vector(-43.0, 71.0) * millimeter,
        vector(-45.5, 68.5) * millimeter,
        vector(-45.5, 62.5) * millimeter
    ]);
    var curbNMask = makeRoundedBoxZ(context, id + "curbNMask",
        -18.5 * millimeter, 22.0 * millimeter,
        -45.5 * millimeter, -31.5 * millimeter,
        62.0 * millimeter, 72.0 * millimeter,
        5.0 * millimeter);
    opBoolean(context, id + "curbNTrim", {
        "operationType" : BooleanOperationType.INTERSECTION,
        "tools" : qUnion([curbNRaw, curbNMask])
    });
    var curbN = qUnion([curbNRaw, qCreatedBy(id + "curbNTrim", EntityType.BODY)]);

    // 3c. Connecting rear tie-web between +v and -v towers (u = +18.0..+22.0, v = -32.5..+12.0, Z = 2..63.5)
    fCuboid(context, id + "towTie", {
        "corner1" : vector(18.0 * millimeter, -32.5 * millimeter, 2.0 * millimeter),
        "corner2" : vector(22.0 * millimeter, 12.0 * millimeter, zBed)
    });

    // 3d. Open-sky +u clamping pedestal (u = +18.0..+53.5, v = -16.0..+16.0, Z = 2..63.5, R=5 mm corners)
    var clampPed = makeRoundedBoxZ(context, id + "clampPed",
        18.0 * millimeter, 53.5 * millimeter,
        -16.0 * millimeter, 16.0 * millimeter,
        2.0 * millimeter, zBed,
        5.0 * millimeter);

    // 3e. Central M3 jacking nut post rising through the open rear fork of the sled (R=2 mm corners)
    var jackPost = makeRoundedBoxZ(context, id + "jackPost",
        31.0 * millimeter, 40.0 * millimeter,
        -4.8 * millimeter, 4.8 * millimeter,
        zBed - 1.0 * millimeter, 72.0 * millimeter,
        2.0 * millimeter);

    var railAdd = doUnion(context, id + "railAdd", [
        towP,
        curbP,
        towN,
        curbN,
        qCreatedBy(id + "towTie", EntityType.BODY),
        clampPed,
        jackPost
    ]);

    // Rail-base subtractions in local frame
    var railCuts = [];
    fCuboid(context, id + "relP", {
        "corner1" : vector(-9.5 * millimeter, 11.2 * millimeter, 57.5 * millimeter),
        "corner2" : vector(9.5 * millimeter, 17.6 * millimeter, zBed + 1.0 * millimeter)
    });
    fCuboid(context, id + "relN", {
        "corner1" : vector(-9.5 * millimeter, -38.3 * millimeter, 57.5 * millimeter),
        "corner2" : vector(9.5 * millimeter, -31.8 * millimeter, zBed + 1.0 * millimeter)
    });
    // Support-free circular Ø16 mm servo cable pass-through bore (replaces square window)
    fCylinder(context, id + "cableTun", {
        "bottomCenter" : vector(0.0 * millimeter, -47.0 * millimeter, 46.0 * millimeter),
        "topCenter" : vector(0.0 * millimeter, -30.0 * millimeter, 46.0 * millimeter),
        "radius" : 8.0 * millimeter
    });
    railCuts = append(railCuts, qCreatedBy(id + "relP", EntityType.BODY));
    railCuts = append(railCuts, qCreatedBy(id + "relN", EntityType.BODY));
    railCuts = append(railCuts, qCreatedBy(id + "cableTun", EntityType.BODY));

    const clampV = [-10.0 * millimeter, 10.0 * millimeter];
    for (var i = 0; i < 2; i += 1)
    {
        fCylinder(context, id + ("clampH" ~ i), {
            "bottomCenter" : vector(45.5 * millimeter, clampV[i], 47.0 * millimeter),
            "topCenter" : vector(45.5 * millimeter, clampV[i], zBed + 1.5 * millimeter),
            "radius" : 1.4 * millimeter
        });
        railCuts = append(railCuts, qCreatedBy(id + ("clampH" ~ i), EntityType.BODY));
    }

    fCylinder(context, id + "jackBore", {
        "bottomCenter" : vector(30.0 * millimeter, 0.0 * millimeter, 66.5 * millimeter),
        "topCenter" : vector(41.0 * millimeter, 0.0 * millimeter, 66.5 * millimeter),
        "radius" : 1.7 * millimeter
    });
    fCuboid(context, id + "jackNut", {
        "corner1" : vector(33.6 * millimeter, -2.85 * millimeter, 63.2 * millimeter),
        "corner2" : vector(36.4 * millimeter, 2.85 * millimeter, 73.0 * millimeter)
    });
    railCuts = append(railCuts, qCreatedBy(id + "jackBore", EntityType.BODY));
    railCuts = append(railCuts, qCreatedBy(id + "jackNut", EntityType.BODY));

    var railFinal = doSubtract(context, id + "railSub", railAdd, railCuts);
    opTransform(context, id + "placeRail", {
        "bodies" : railFinal,
        "transform" : servoFrame
    });
    addParts = append(addParts, railFinal);

    var solid = doUnion(context, id + "motorAdd", addParts);

    // Subtractions on standpipe: full Ø23.6 mm pass-through bore & Ø60 x 20.5 mm bottom recess
    var cuts = [];
    fCylinder(context, id + "pipeBore", {
        "bottomCenter" : vector(xs, ys, 18.0 * millimeter),
        "topCenter" : vector(xs, ys, zSpigotTop + 4.0 * millimeter),
        "radius" : pipeBoreDia / 2
    });
    cuts = append(cuts, qCreatedBy(id + "pipeBore", EntityType.BODY));

    fCylinder(context, id + "botSeat", {
        "bottomCenter" : vector(xs, ys, -1.0 * millimeter),
        "topCenter" : vector(xs, ys, 20.5 * millimeter),
        "radius" : 30.0 * millimeter
    });
    cuts = append(cuts, qCreatedBy(id + "botSeat", EntityType.BODY));

    return doSubtract(context, id + "motorCut", solid, cuts);
}

/* -------------------------------------------------------------------------
 * 3B. 09_Suporte_Servo_Ajustavel: Sliding MG996R Sled (Printable, Zero Supports)
 * ------------------------------------------------------------------------- */
function buildServoSled(context is Context, id is Id, servoSledFrame is Transform) returns Query
{
    const zBot = 63.5 * millimeter;
    const zTop = 69.5 * millimeter;

    var sledBody = makeRoundedBoxZ(context, id + "body",
        -14.0 * millimeter, 14.0 * millimeter,
        -39.0 * millimeter, 18.5 * millimeter,
        zBot, zTop, 2.0 * millimeter);

    var sledNoseP = makeExtrudedYZProfile(context, id + "noseP", -14.0 * millimeter, 14.0 * millimeter, [
        vector(17.0, 63.5) * millimeter,
        vector(21.65, 63.5) * millimeter,
        vector(19.15, 69.5) * millimeter,
        vector(17.0, 69.5) * millimeter,
        vector(17.0, 63.5) * millimeter
    ]);

    var sledNoseN = makeExtrudedYZProfile(context, id + "noseN", -14.0 * millimeter, 14.0 * millimeter, [
        vector(-41.65, 63.5) * millimeter,
        vector(-37.0, 63.5) * millimeter,
        vector(-37.0, 69.5) * millimeter,
        vector(-39.15, 69.5) * millimeter,
        vector(-41.65, 63.5) * millimeter
    ]);

    var forkBridge = makeRoundedBoxZ(context, id + "forkBridge",
        12.0 * millimeter, 27.0 * millimeter,
        -14.5 * millimeter, 14.5 * millimeter,
        zBot, zTop, 2.0 * millimeter);
    var fingerP = makeRoundedBoxZ(context, id + "fingerP",
        24.0 * millimeter, 52.5 * millimeter,
        5.5 * millimeter, 14.5 * millimeter,
        zBot, zTop, 2.0 * millimeter);
    var fingerN = makeRoundedBoxZ(context, id + "fingerN",
        24.0 * millimeter, 52.5 * millimeter,
        -14.5 * millimeter, -5.5 * millimeter,
        zBot, zTop, 2.0 * millimeter);

    var sledAdd = doUnion(context, id + "add", [
        sledBody, sledNoseP, sledNoseN, forkBridge, fingerP, fingerN
    ]);

    var cuts = [];
    fCuboid(context, id + "srvBay", {
        "corner1" : vector(-10.2 * millimeter, -31.0 * millimeter, zBot - 1.0 * millimeter),
        "corner2" : vector(10.2 * millimeter, 10.3 * millimeter, zTop + 1.0 * millimeter)
    });
    cuts = append(cuts, qCreatedBy(id + "srvBay", EntityType.BODY));

    const srvU = [-5.0 * millimeter, 5.0 * millimeter];
    const srvV = [14.4 * millimeter, -35.1 * millimeter];
    for (var ix = 0; ix < 2; ix += 1)
    {
        for (var iy = 0; iy < 2; iy += 1)
        {
            fCylinder(context, id + ("sHole" ~ ix ~ iy), {
                "bottomCenter" : vector(srvU[ix], srvV[iy], zBot - 1.0 * millimeter),
                "topCenter" : vector(srvU[ix], srvV[iy], zTop + 1.0 * millimeter),
                "radius" : 1.4 * millimeter
            });
            cuts = append(cuts, qCreatedBy(id + ("sHole" ~ ix ~ iy), EntityType.BODY));
        }
    }

    const slotV = [-10.0 * millimeter, 10.0 * millimeter];
    for (var i = 0; i < 2; i += 1)
    {
        cuts = append(cuts, makePillZ(context, id + ("slot" ~ i),
            45.5 * millimeter, slotV[i],
            7.4 * millimeter, 3.4 * millimeter,
            zBot - 1.0 * millimeter, zTop + 1.0 * millimeter));
    }

    var sledFinal = doSubtract(context, id + "sub", sledAdd, cuts);
    opTransform(context, id + "placeSled", {
        "bodies" : sledFinal,
        "transform" : servoSledFrame
    });
    return sledFinal;
}

/* -------------------------------------------------------------------------
 * 4. Gears V2: 05_Engrenagem_26T_V2 (Shaft) + 06_Engrenagem_52T_Servo (Servo)
 *    1:2 Overdrive Ratio -> 180 deg Servo produces 360 deg Thruster Rotation
 * ------------------------------------------------------------------------- */
function buildGearsV2(context is Context, id is Id,
                      xs is ValueWithUnits, ys is ValueWithUnits,
                      xm is ValueWithUnits, ym is ValueWithUnits,
                      zGearBot is ValueWithUnits, pipeBoreDia is ValueWithUnits,
                      spigotOD is ValueWithUnits) returns map
{
    var gearCtx = RUDDER_GEAR::build();
    opMergeContexts(context, id + "gearImport", { "contextFrom" : gearCtx });

    var allGearBodies = qCreatedBy(id + "gearImport", EntityType.BODY);
    var gearSolids = evaluateQuery(context, qBodyType(allGearBodies, BodyType.SOLID));
    var gear26 = qNothing();
    var gear52 = qNothing();
    var trash = evaluateQuery(context, qSubtraction(allGearBodies, qBodyType(allGearBodies, BodyType.SOLID)));

    for (var b in gearSolids)
    {
        var bb = evBox3d(context, { "topology" : b, "tight" : true });
        var dx = bb.maxCorner[0] - bb.minCorner[0];
        var dy = bb.maxCorner[1] - bb.minCorner[1];
        var dz = bb.maxCorner[2] - bb.minCorner[2];
        if (dx > 38.0 * millimeter && dx < 46.0 * millimeter &&
            dy > 38.0 * millimeter && dy < 46.0 * millimeter &&
            dz > 10.0 * millimeter)
        {
            gear26 = b;
        }
        else if (dx > 75.0 * millimeter && dx < 86.0 * millimeter &&
                 dy > 75.0 * millimeter && dy < 86.0 * millimeter &&
                 dz > 10.0 * millimeter)
        {
            gear52 = b;
        }
        else
        {
            trash = append(trash, b);
        }
    }
    if (size(trash) > 0)
    {
        opDeleteBodies(context, id + "delOtherGears", { "entities" : qUnion(trash) });
    }

    // --- A. 05_Engrenagem_26T_V2 on Rudder Shaft (xs, ys) ---
    var bb26_0 = evBox3d(context, { "topology" : gear26, "tight" : true });
    var gx26 = (bb26_0.minCorner[0] + bb26_0.maxCorner[0]) / 2;
    var gy26 = (bb26_0.minCorner[1] + bb26_0.maxCorner[1]) / 2;

    fCylinder(context, id + "preBore26", {
        "bottomCenter" : vector(gx26, gy26, bb26_0.minCorner[2] - 5.0 * millimeter),
        "topCenter" : vector(gx26, gy26, bb26_0.maxCorner[2] + 5.0 * millimeter),
        "radius" : pipeBoreDia / 2
    });
    var gear26Bored = doSubtract(context, id + "subPre26", gear26, [qCreatedBy(id + "preBore26", EntityType.BODY)]);

    var bb26 = evBox3d(context, { "topology" : gear26Bored, "tight" : true });
    opTransform(context, id + "placeGear26", {
        "bodies" : gear26Bored,
        "transform" : transform(vector(xs - gx26, ys - gy26, zGearBot - bb26.minCorner[2]))
    });

    fCylinder(context, id + "skirt26", {
        "bottomCenter" : vector(xs, ys, 77.2 * millimeter),
        "topCenter" : vector(xs, ys, 82.8 * millimeter),
        "radius" : 17.5 * millimeter
    });
    fCylinder(context, id + "neck26", {
        "bottomCenter" : vector(xs, ys, 93.0 * millimeter),
        "topCenter" : vector(xs, ys, 95.2 * millimeter),
        "radius" : 17.0 * millimeter
    });
    fCylinder(context, id + "clutch26", {
        "bottomCenter" : vector(xs, ys, 95.0 * millimeter),
        "topCenter" : vector(xs, ys, 102.0 * millimeter),
        "radius" : 20.0 * millimeter
    });
    var gear26Solid = doUnion(context, id + "addHubs26", [
        gear26Bored,
        qCreatedBy(id + "skirt26", EntityType.BODY),
        qCreatedBy(id + "neck26", EntityType.BODY),
        qCreatedBy(id + "clutch26", EntityType.BODY)
    ]);

    fCylinder(context, id + "bore26", {
        "bottomCenter" : vector(xs, ys, 75.0 * millimeter),
        "topCenter" : vector(xs, ys, 104.0 * millimeter),
        "radius" : pipeBoreDia / 2
    });
    fCylinder(context, id + "spigotPocket", {
        "bottomCenter" : vector(xs, ys, 76.0 * millimeter),
        "topCenter" : vector(xs, ys, 82.0 * millimeter),
        "radius" : (spigotOD + 0.4 * millimeter) / 2
    });
    fCuboid(context, id + "slotL", {
        "corner1" : vector(xs - 21.0 * millimeter, ys - 22.0 * millimeter, 96.0 * millimeter),
        "corner2" : vector(xs - 14.0 * millimeter, ys + 22.0 * millimeter, 103.5 * millimeter)
    });
    fCuboid(context, id + "slotR", {
        "corner1" : vector(xs + 15.5 * millimeter, ys - 22.0 * millimeter, 96.0 * millimeter),
        "corner2" : vector(xs + 21.0 * millimeter, ys + 22.0 * millimeter, 103.5 * millimeter)
    });

    var gear26Final = doSubtract(context, id + "cutGear26", gear26Solid, [
        qCreatedBy(id + "bore26", EntityType.BODY),
        qCreatedBy(id + "spigotPocket", EntityType.BODY),
        qCreatedBy(id + "slotL", EntityType.BODY),
        qCreatedBy(id + "slotR", EntityType.BODY)
    ]);

    // --- B. 06_Engrenagem_52T_Servo on MG996R Servo (xmEff, ymEff) ---
    var bb52 = evBox3d(context, { "topology" : gear52, "tight" : true });
    var gx52 = (bb52.minCorner[0] + bb52.maxCorner[0]) / 2;
    var gy52 = (bb52.minCorner[1] + bb52.maxCorner[1]) / 2;
    opTransform(context, id + "placeGear52", {
        "bodies" : gear52,
        "transform" : transform(vector(xm - gx52, ym - gy52, zGearBot - bb52.minCorner[2]))
    });

    return { "gear26" : gear26Final, "gear52" : gear52 };
}

/* -------------------------------------------------------------------------
 * 5. 07_Camisa_Berco_Motor: Flush Ø58x20 mm Berco (Inward 50x10x5 mm Pocket) + Ø23 mm Sleeve
 * ------------------------------------------------------------------------- */
function buildMotorSleeveCartridge(context is Context, id is Id,
                                   xs is ValueWithUnits, ys is ValueWithUnits,
                                   sleeveOD is ValueWithUnits, tubeBoreDia is ValueWithUnits) returns Query
{
    const sleeveR = sleeveOD / 2;

    fCylinder(context, id + "bercoCyl", {
        "bottomCenter" : vector(xs, ys, 0.0 * millimeter),
        "topCenter" : vector(xs, ys, 20.0 * millimeter),
        "radius" : 29.0 * millimeter
    });

    fCylinder(context, id + "sleeve", {
        "bottomCenter" : vector(xs, ys, 19.0 * millimeter),
        "topCenter" : vector(xs, ys, 114.0 * millimeter),
        "radius" : sleeveR
    });

    var solid = doUnion(context, id + "slvAdd", [
        qCreatedBy(id + "bercoCyl", EntityType.BODY),
        qCreatedBy(id + "sleeve", EntityType.BODY)
    ]);

    var cuts = [];

    cuts = append(cuts, makePillZ(context, id + "pillPocket", xs, ys,
        50.0 * millimeter, 10.0 * millimeter,
        -1.0 * millimeter, 5.0 * millimeter));

    const thrX = [xs - 20.0 * millimeter, xs + 20.0 * millimeter];
    for (var i = 0; i < 2; i += 1)
    {
        fCylinder(context, id + ("thrHole" ~ i), {
            "bottomCenter" : vector(thrX[i], ys, -1.0 * millimeter),
            "topCenter" : vector(thrX[i], ys, 18.0 * millimeter),
            "radius" : 1.3 * millimeter
        });
        cuts = append(cuts, qCreatedBy(id + ("thrHole" ~ i), EntityType.BODY));
    }

    const grooveZ = [34.0 * millimeter, 64.0 * millimeter];
    for (var i = 0; i < 2; i += 1)
    {
        fCylinder(context, id + ("grvOut" ~ i), {
            "bottomCenter" : vector(xs, ys, grooveZ[i]),
            "topCenter" : vector(xs, ys, grooveZ[i] + 2.2 * millimeter),
            "radius" : sleeveR + 1.0 * millimeter
        });
        fCylinder(context, id + ("grvIn" ~ i), {
            "bottomCenter" : vector(xs, ys, grooveZ[i] - 0.5 * millimeter),
            "topCenter" : vector(xs, ys, grooveZ[i] + 2.7 * millimeter),
            "radius" : sleeveR - 1.3 * millimeter
        });
        var ring = doSubtract(context, id + ("grvRing" ~ i),
            qCreatedBy(id + ("grvOut" ~ i), EntityType.BODY),
            [qCreatedBy(id + ("grvIn" ~ i), EntityType.BODY)]);
        cuts = append(cuts, ring);
    }

    fCylinder(context, id + "neckOut", {
        "bottomCenter" : vector(xs, ys, 102.5 * millimeter),
        "topCenter" : vector(xs, ys, 108.5 * millimeter),
        "radius" : sleeveR + 2.0 * millimeter
    });
    fCuboid(context, id + "neckKeep", {
        "corner1" : vector(xs - 8.2 * millimeter, ys - 7.8 * millimeter, 102.0 * millimeter),
        "corner2" : vector(xs + 7.2 * millimeter, ys + 9.0 * millimeter, 109.0 * millimeter)
    });
    var neckCut = doSubtract(context, id + "neckRing",
        qCreatedBy(id + "neckOut", EntityType.BODY),
        [qCreatedBy(id + "neckKeep", EntityType.BODY)]);
    cuts = append(cuts, neckCut);

    fCylinder(context, id + "tubeBore", {
        "bottomCenter" : vector(xs, ys, -1.0 * millimeter),
        "topCenter" : vector(xs, ys, 116.0 * millimeter),
        "radius" : tubeBoreDia / 2
    });
    cuts = append(cuts, qCreatedBy(id + "tubeBore", EntityType.BODY));

    return doSubtract(context, id + "slvCut", solid, cuts);
}

/* -------------------------------------------------------------------------
 * 6. 08_Trava_Engate_Rapido: Side-Entry Snap-Fit Keyed C-Coupler (+Y entry)
 *    100% Support-Free: Print UPSIDE-DOWN flat on Z = zTop (108.38 mm)!
 *    All features (bridge, tangs, pull-tab lip, U-slot, detents) grow vertically from Z = zTop.
 * ------------------------------------------------------------------------- */
function buildQuickCoupler(context is Context, id is Id,
                           xs is ValueWithUnits, ys is ValueWithUnits,
                           couplerClr is ValueWithUnits) returns Query
{
    const c = couplerClr;
    const zClr = c + 0.02 * millimeter; // 0.12 mm/side @ c=0.10 -> 0.24 mm total Z play (was 0.60 mm)
    const zBot = 102.5 * millimeter + zClr;
    const zTop = 108.5 * millimeter - zClr;

    var bridge = makeRoundedBoxZ(context, id + "bridge",
        xs - 21.0 * millimeter, xs + 21.0 * millimeter,
        ys - 13.5 * millimeter, ys + 22.0 * millimeter,
        zBot, zTop,
        3.0 * millimeter);

    // Drive tangs mating with 05_Engrenagem_26T_V2 slotL (xs-14.0) & slotR (xs+15.5)
    fCuboid(context, id + "tangL", {
        "corner1" : vector(xs - 19.6 * millimeter, ys - 12.5 * millimeter, 96.2 * millimeter),
        "corner2" : vector(xs - 14.0 * millimeter - c, ys + 12.5 * millimeter, zBot + 0.2 * millimeter)
    });
    fCuboid(context, id + "tangR", {
        "corner1" : vector(xs + 15.5 * millimeter + c, ys - 12.5 * millimeter, 96.2 * millimeter),
        "corner2" : vector(xs + 19.6 * millimeter, ys + 12.5 * millimeter, zBot + 0.2 * millimeter)
    });

    // Support-free pull handle: 100% flush with bridge top (Z = zTop) + downward finger-grip lip
    // (Y = ys+21.0..26.5 -> +1.0 mm clear of Ø40 clutch, Z = 98.5..zTop -> +5.5 mm clear above 26T gear)
    var handle = makeRoundedBoxZ(context, id + "handle",
        xs - 13.0 * millimeter, xs + 13.0 * millimeter,
        ys + 21.0 * millimeter, ys + 26.5 * millimeter,
        98.5 * millimeter, zTop,
        2.5 * millimeter);

    var solid = doUnion(context, id + "cplAdd", [
        bridge,
        qCreatedBy(id + "tangL", EntityType.BODY),
        qCreatedBy(id + "tangR", EntityType.BODY),
        handle
    ]);

    // U-slot mating with 07_Camisa_Berco_Motor neck (X = [xs-8.2, xs+7.2], Y = [ys-7.8, ys+9.0])
    const slotXMin = xs - 8.2 * millimeter - c;
    const slotXMax = xs + 7.2 * millimeter + c;
    fCuboid(context, id + "uSlot", {
        "corner1" : vector(slotXMin, ys - 15.5 * millimeter, 101.5 * millimeter),
        "corner2" : vector(slotXMax, ys + 9.0 * millimeter + c, 109.5 * millimeter)
    });
    fCuboid(context, id + "uFlare", {
        "corner1" : vector(xs - 9.9 * millimeter, ys - 15.5 * millimeter, 101.5 * millimeter),
        "corner2" : vector(xs + 8.9 * millimeter, ys - 10.5 * millimeter, 109.5 * millimeter)
    });

    var cplCut = doSubtract(context, id + "cplSlot", solid, [
        qCreatedBy(id + "uSlot", EntityType.BODY),
        qCreatedBy(id + "uFlare", EntityType.BODY)
    ]);

    // Tight snap-fit detents: back edge at ys - 7.95 mm (0.15 mm from neck -Y face @ ys - 7.80 mm),
    // 0.30 mm radial snap interference per side @ c=0.10 (r=0.40 mm protruding into slot)
    fCylinder(context, id + "detL", {
        "bottomCenter" : vector(slotXMin, ys - 8.35 * millimeter, zBot + 0.15 * millimeter),
        "topCenter" : vector(slotXMin, ys - 8.35 * millimeter, zTop - 0.15 * millimeter),
        "radius" : 0.40 * millimeter
    });
    fCylinder(context, id + "detR", {
        "bottomCenter" : vector(slotXMax, ys - 8.35 * millimeter, zBot + 0.15 * millimeter),
        "topCenter" : vector(slotXMax, ys - 8.35 * millimeter, zTop - 0.15 * millimeter),
        "radius" : 0.40 * millimeter
    });

    return doUnion(context, id + "cplFinal", [
        cplCut,
        qCreatedBy(id + "detL", EntityType.BODY),
        qCreatedBy(id + "detR", EntityType.BODY)
    ]);
}

/* -------------------------------------------------------------------------
 * 7. Reference Hardware (Carrier V1 Box, Carbon Tube, MR60-M, MG996R, M3 Adjust Screws)
 * ------------------------------------------------------------------------- */
function buildReferenceHardware(context is Context, id is Id,
                                xs is ValueWithUnits, ys is ValueWithUnits,
                                servoFrame is Transform, servoSledFrame is Transform,
                                meshOffset is ValueWithUnits, skipElectronicsBox is boolean)
{
    // 1. REF_Caixa_V1 (107.6 x 107.6 x 60.0 mm seated in tilted electronics cradle)
    if (!skipElectronicsBox)
    {
        var refBox = makeRoundedBoxZ(context, id + "box",
            -53.8 * millimeter, 53.8 * millimeter,
            -53.8 * millimeter, 53.8 * millimeter,
            0.0 * millimeter, 60.0 * millimeter,
            4.5 * millimeter);
        opTransform(context, id + "placeBox", {
            "bodies" : refBox,
            "transform" : getElectronicsBoxTransform()
        });
        nameAndColor(context, refBox, "REF_Caixa_V1", color(0.22, 0.25, 0.29, 0.55));
    }

    // 2. REF_Tubo_Carbono_10x8 (Ø10 x Ø8 mm carbon shaft seated from Z=5 mm pill pocket top)
    fCylinder(context, id + "carbOut", {
        "bottomCenter" : vector(xs, ys, 5.0 * millimeter),
        "topCenter" : vector(xs, ys, 120.0 * millimeter),
        "radius" : 5.0 * millimeter
    });
    fCylinder(context, id + "carbIn", {
        "bottomCenter" : vector(xs, ys, 4.0 * millimeter),
        "topCenter" : vector(xs, ys, 121.0 * millimeter),
        "radius" : 4.0 * millimeter
    });
    var carb = doSubtract(context, id + "carbTube",
        qCreatedBy(id + "carbOut", EntityType.BODY),
        [qCreatedBy(id + "carbIn", EntityType.BODY)]);
    nameAndColor(context, carb, "REF_Tubo_Carbono_10x8", color(0.10, 0.10, 0.12));

    // 3. REF_Ficha_MR60_M (20.2 x 9.8 x 17.7 mm Amass MR60-M above tube exit)
    var mr60 = makePillZ(context, id + "mr60", xs, ys,
        20.2 * millimeter, 9.8 * millimeter,
        123.0 * millimeter, 140.7 * millimeter);
    nameAndColor(context, mr60, "REF_Ficha_MR60_M", color(0.95, 0.78, 0.08));

    // 4. REF_Servo_MG996R oriented along local v inside 09_Suporte_Servo_Ajustavel
    fCuboid(context, id + "srvBody", {
        "corner1" : vector(-10.0 * millimeter, -30.7 * millimeter, 42.5 * millimeter),
        "corner2" : vector(10.0 * millimeter, 10.0 * millimeter, 79.5 * millimeter)
    });
    fCuboid(context, id + "srvFlange", {
        "corner1" : vector(-10.0 * millimeter, -37.6 * millimeter, 69.5 * millimeter),
        "corner2" : vector(10.0 * millimeter, 16.9 * millimeter, 72.0 * millimeter)
    });
    fCylinder(context, id + "srvSpline", {
        "bottomCenter" : vector(0.0 * millimeter, 0.0 * millimeter, 79.0 * millimeter),
        "topCenter" : vector(0.0 * millimeter, 0.0 * millimeter, 86.0 * millimeter),
        "radius" : 3.0 * millimeter
    });
    var srv = doUnion(context, id + "srvAdd", [
        qCreatedBy(id + "srvBody", EntityType.BODY),
        qCreatedBy(id + "srvFlange", EntityType.BODY),
        qCreatedBy(id + "srvSpline", EntityType.BODY)
    ]);
    opTransform(context, id + "placeSrv", {
        "bodies" : srv,
        "transform" : servoSledFrame
    });
    nameAndColor(context, srv, "REF_Servo_MG996R", color(0.15, 0.16, 0.18, 0.65));
    const srvOrigin = servoSledFrame * vector(0 * millimeter, 0 * millimeter, 63.5 * millimeter);
    const srvU = normalize((servoSledFrame * vector(1 * millimeter, 0 * millimeter, 63.5 * millimeter)) - srvOrigin);
    const srvV = normalize((servoSledFrame * vector(0 * millimeter, 1 * millimeter, 63.5 * millimeter)) - srvOrigin);
    addNamedMC(context, id + "mcServoRef", srv, coordSystem(srvOrigin, srvV, srvU), "MC_Servo_Ref");

    // 5. REF_Parafusos_Ajuste_M3 (2x open-sky vertical M3x16 clamping bolts + 1x horizontal M3x16 jacking screw)
    const clampV = [-10.0 * millimeter, 10.0 * millimeter];
    for (var i = 0; i < 2; i += 1)
    {
        fCylinder(context, id + ("cbSh" ~ i), {
            "bottomCenter" : vector(45.5 * millimeter, clampV[i], 53.5 * millimeter),
            "topCenter" : vector(45.5 * millimeter, clampV[i], 69.8 * millimeter),
            "radius" : 1.5 * millimeter
        });
        fCylinder(context, id + ("cbHd" ~ i), {
            "bottomCenter" : vector(45.5 * millimeter, clampV[i], 69.5 * millimeter),
            "topCenter" : vector(45.5 * millimeter, clampV[i], 72.5 * millimeter),
            "radius" : 2.75 * millimeter
        });
        var cb = doUnion(context, id + ("cbU" ~ i), [
            qCreatedBy(id + ("cbSh" ~ i), EntityType.BODY),
            qCreatedBy(id + ("cbHd" ~ i), EntityType.BODY)
        ]);
        opTransform(context, id + ("placeCb" ~ i), {
            "bodies" : cb,
            "transform" : servoFrame
        });
        nameAndColor(context, cb, "REF_Parafuso_Trava_M3_" ~ (i + 1), color(0.75, 0.78, 0.82));
    }

    // Horizontal M3x16 jacking screw pushing dead-center (v = 0, Z = 66.5) against sled bridge at u = 27.0 + meshOffset
    const uTip = 27.0 * millimeter + meshOffset;
    fCylinder(context, id + "jbSh", {
        "bottomCenter" : vector(uTip, 0.0 * millimeter, 66.5 * millimeter),
        "topCenter" : vector(uTip + 16.0 * millimeter, 0.0 * millimeter, 66.5 * millimeter),
        "radius" : 1.5 * millimeter
    });
    fCylinder(context, id + "jbHd", {
        "bottomCenter" : vector(uTip + 15.7 * millimeter, 0.0 * millimeter, 66.5 * millimeter),
        "topCenter" : vector(uTip + 18.7 * millimeter, 0.0 * millimeter, 66.5 * millimeter),
        "radius" : 2.75 * millimeter
    });
    var jb = doUnion(context, id + "jbU", [
        qCreatedBy(id + "jbSh", EntityType.BODY),
        qCreatedBy(id + "jbHd", EntityType.BODY)
    ]);
    opTransform(context, id + "placeJb", {
        "bodies" : jb,
        "transform" : servoFrame
    });
    nameAndColor(context, jb, "REF_Parafuso_Encosto_M3", color(0.85, 0.25, 0.20));
}
