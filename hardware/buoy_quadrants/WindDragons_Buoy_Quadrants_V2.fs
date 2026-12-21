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
 *   01_Quadrante_Bateria : +X/+Y quadrant (raised -18 deg cradle for Carrier_V1_Case_3D + waterproof LoRa RP-SMA antenna boss)
 *   02_Quadrante_Ancora  : +X/-Y quadrant (Compact Winch V2 captive 22.6 deg dovetail rail)
 *   03_Quadrante_Placa   : -X/+Y quadrant (clean open battery bay)
 *   04_Quadrante_Motor   : -X/-Y quadrant (wide Ø23.6 mm waterproof standpipe + guided -45 deg sliding rail base & M3 jacking screw wall)
 *   All 4 quadrants share symmetric bulkhead walls (4.0 mm default), 28 mm upper sloped seam band with 45-deg
 *   anti-warp L-flange rib, continuous male/female tongue-and-groove alignment, and 2x concentric M4 seam bolts.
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
export const ANT_RAD_BOUNDS    = { (millimeter) : [138.0, 148.0, 175.0] } as LengthBoundSpec;
export const ANT_BORE_BOUNDS   = { (millimeter) : [6.2, 6.5, 7.0] } as LengthBoundSpec;
export const BULKHEAD_T_BOUNDS = { (millimeter) : [3.0, 4.0, 5.0] } as LengthBoundSpec;
export const SEAM_BAND_BOUNDS  = { (millimeter) : [22.0, 28.0, 36.0] } as LengthBoundSpec;
export const SEAM_CLR_BOUNDS   = { (millimeter) : [0.10, 0.20, 0.40] } as LengthBoundSpec;
export const EYELET_BORE_BOUNDS = { (millimeter) : [6.5, 8.0, 10.0] } as LengthBoundSpec;
export const EYELET_WALL_BOUNDS = { (millimeter) : [3.5, 5.0, 7.0] } as LengthBoundSpec;

export enum AntennaMountQuad
{
    annotation { "Name" : "Q1 Electronics Cradle (+X/+Y, 45 deg)" }
    Q1_ELECTRONICS,
    annotation { "Name" : "Q3 Orange Bay (-X/+Y, 135 deg)" }
    Q3_ORANGE,
    annotation { "Name" : "None (Disabled)" }
    NONE
}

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

        annotation { "Name" : "LoRa RP-SMA Antenna Boss Quadrant", "Default" : AntennaMountQuad.Q1_ELECTRONICS }
        definition.antennaQuad is AntennaMountQuad;

        annotation { "Name" : "LoRa Antenna Boss Radial Distance" }
        isLength(definition.antRadius, ANT_RAD_BOUNDS);

        annotation { "Name" : "LoRa RP-SMA Bulkhead Bore Dia" }
        isLength(definition.antBoreDia, ANT_BORE_BOUNDS);

        annotation { "Name" : "Bulkhead Wall Thickness (Symmetric)" }
        isLength(definition.bulkheadThick, BULKHEAD_T_BOUNDS);

        annotation { "Name" : "Upper Seam Band Width (Anti-Warp)" }
        isLength(definition.seamBandWidth, SEAM_BAND_BOUNDS);

        annotation { "Name" : "Seam Tongue-and-Groove Clearance" }
        isLength(definition.seamJointClr, SEAM_CLR_BOUNDS);

        annotation { "Name" : "Add 45-deg Anti-Warp L-Flange Rib", "Default" : true }
        definition.addAntiWarpRib is boolean;

        annotation { "Name" : "Add Male/Female Seam Tongue-and-Groove", "Default" : true }
        definition.addSeamInterlock is boolean;

        annotation { "Name" : "Upper Eyelet Bore Dia (8mm for 6mm rope)" }
        isLength(definition.eyeletBoreDia, EYELET_BORE_BOUNDS);

        annotation { "Name" : "Upper Eyelet Wall Thickness" }
        isLength(definition.eyeletWall, EYELET_WALL_BOUNDS);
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
                wellRIn, wellROut, zWellTop, zCollarTop,
                definition.bulkheadThick, definition.seamBandWidth, definition.seamJointClr,
                definition.addAntiWarpRib, definition.addSeamInterlock,
                definition.eyeletBoreDia, definition.eyeletWall);
            var qBatOut = buildElectronicsQuadrant(context, id + "placa", qBatUpg, definition.caseClear);
            if (definition.antennaQuad == AntennaMountQuad.Q1_ELECTRONICS)
            {
                qBatOut = addLoraAntennaBoss(context, id + "antBossQ1", qBatOut,
                    definition.antRadius, 45 * degree, definition.antBoreDia);
            }
            nameAndColor(context, qBatOut, "01_Quadrante_Bateria", color(0.18, 0.34, 0.62));

            var qAncUpg = upgradeQuadrantWellAndCollar(context, id + "upgQ2", qAncoraBase, 1, -1, -83.601 * degree,
                wellRIn, wellROut, zWellTop, zCollarTop,
                definition.bulkheadThick, definition.seamBandWidth, definition.seamJointClr,
                definition.addAntiWarpRib, definition.addSeamInterlock,
                definition.eyeletBoreDia, definition.eyeletWall);
            var qAncOut = buildAnchorWinchQuadrant(context, id + "winchPed", qAncUpg, wellROut, definition.useCompactWinchV2);
            nameAndColor(context, qAncOut, "02_Quadrante_Ancora", color(0.88, 0.45, 0.08));

            var qPlacaOut = upgradeQuadrantWellAndCollar(context, id + "upgQ3", qPlaca, -1, 1, 96.399 * degree,
                wellRIn, wellROut, zWellTop, zCollarTop,
                definition.bulkheadThick, definition.seamBandWidth, definition.seamJointClr,
                definition.addAntiWarpRib, definition.addSeamInterlock,
                definition.eyeletBoreDia, definition.eyeletWall);
            if (definition.antennaQuad == AntennaMountQuad.Q3_ORANGE)
            {
                qPlacaOut = addLoraAntennaBoss(context, id + "antBossQ3", qPlacaOut,
                    definition.antRadius, 135 * degree, definition.antBoreDia);
            }
            nameAndColor(context, qPlacaOut, "03_Quadrante_Placa", color(0.92, 0.50, 0.12));

            var qMotUpg = upgradeQuadrantWellAndCollar(context, id + "upgQ4", qMotorBase, -1, -1, -173.601 * degree,
                wellRIn, wellROut, zWellTop, zCollarTop,
                definition.bulkheadThick, definition.seamBandWidth, definition.seamJointClr,
                definition.addAntiWarpRib, definition.addSeamInterlock,
                definition.eyeletBoreDia, definition.eyeletWall);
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
                definition.meshOffset, definition.testIslandMode,
                definition.antennaQuad, definition.antRadius);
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
 * 1C. Shared Quadrant Upgrade: Symmetric Bulkheads, Anti-Warp L-Rib, Tongue-and-Groove Seam,
 *     Enlarged/Raised Central Well + Continuous 32.7-deg Hull Slope to Collar
 * Thickens original asymmetric (3.0/2.0 mm) bulkheads inward to symmetric tWall (4.0 mm default),
 * widens the upper sloped seam band (28.0 mm) with a 0%-support 45-deg anti-warp L-flange rib,
 * adds continuous CW-male / CCW-female trapezoidal tongue-and-groove seam indexing, and drills 2x M4
 * seam bolt holes (R=119 mm near collar + R=160 mm) while keeping the top collar at Z = 207.0 mm.
 * ------------------------------------------------------------------------- */
function thickenBulkheadFace(context is Context, id is Id, qTarget is Query,
                             inDir is Vector, origT is ValueWithUnits, deltaT is ValueWithUnits) returns Query
{
    if (deltaT <= 0.05 * millimeter)
    {
        return qTarget;
    }

    var matchFaces = [];
    for (var f in evaluateQuery(context, qOwnedByBody(qTarget, EntityType.FACE)))
    {
        var pl = try silent(evPlane(context, { "face" : f }));
        if (pl != undefined &&
            dot(pl.normal, inDir) > 0.999 &&
            abs(dot(pl.origin, inDir) - origT) < 0.25 * millimeter)
        {
            var bb = evBox3d(context, { "topology" : f, "tight" : true });
            var rMinAxis = (abs(inDir[1]) > 0.5)
                ? min(abs(bb.minCorner[0]), abs(bb.maxCorner[0]))
                : min(abs(bb.minCorner[1]), abs(bb.maxCorner[1]));
            if (rMinAxis < 225.0 * millimeter)
            {
                matchFaces = append(matchFaces, f);
            }
        }
    }

    if (size(matchFaces) == 0)
    {
        return qTarget;
    }

    var offsetOk = false;
    try silent
    {
        opOffsetFace(context, id + "off", {
            "moveFaces" : qUnion(matchFaces),
            "offsetDistance" : deltaT
        });
        offsetOk = true;
    }
    if (offsetOk)
    {
        return qTarget;
    }

    var addBodies = [qTarget];
    for (var i = 0; i < size(matchFaces); i += 1)
    {
        opExtrude(context, id + ("ext" ~ i), {
            "entities" : matchFaces[i],
            "direction" : inDir,
            "endBound" : BoundingType.BLIND,
            "endDepth" : deltaT + 0.1 * millimeter
        });
        var b = qCreatedBy(id + ("ext" ~ i), EntityType.BODY);
        opTransform(context, id + ("mv" ~ i), {
            "bodies" : b,
            "transform" : transform(-0.1 * millimeter * inDir)
        });
        addBodies = append(addBodies, b);
    }
    return doUnion(context, id + "u", addBodies);
}

function makeSlopedProfileLoft(context is Context, id is Id, isYBulkhead is boolean,
                               xSign is number, ySign is number,
                               r0 is ValueWithUnits, r1 is ValueWithUnits,
                               slopeRate is number, cCut is number,
                               ptsLocalUZ is array) returns Query
{
    const plNormal = isYBulkhead ? vector(ySign, 0, 0) : vector(0, -xSign, 0);
    const plX      = isYBulkhead ? vector(0, ySign, 0) : vector(xSign, 0, 0);
    const radii    = [r0, r1];

    for (var k = 0; k < 2; k += 1)
    {
        const rVal = radii[k];
        const zB = ((cCut - (rVal / millimeter)) / slopeRate) * millimeter;
        const origin = isYBulkhead
            ? vector(xSign * rVal, 0 * millimeter, 0 * millimeter)
            : vector(0 * millimeter, ySign * rVal, 0 * millimeter);
        const skPlane = plane(origin, plNormal, plX);

        var sk = newSketchOnPlane(context, id + ("sk" ~ k), { "sketchPlane" : skPlane });
        var pts = [];
        for (var p in ptsLocalUZ)
        {
            pts = append(pts, vector(p[0], zB + p[1]));
        }
        skPolyline(sk, "prof", { "points" : pts });
        skSolve(sk);
    }

    opLoft(context, id + "loft", {
        "profileSubqueries" : [qSketchRegion(id + "sk0"), qSketchRegion(id + "sk1")],
        "bodyType" : ToolBodyType.SOLID
    });
    opDeleteBodies(context, id + "delSk", {
        "entities" : qUnion([
            qCreatedBy(id + "sk0", EntityType.BODY),
            qCreatedBy(id + "sk1", EntityType.BODY)
        ])
    });
    return qCreatedBy(id + "loft", EntityType.BODY);
}

function upgradeQuadrantWellAndCollar(context is Context, id is Id, qBody is Query,
                                      xSign is number, ySign is number, bossAngle is ValueWithUnits,
                                      wellRIn is ValueWithUnits, wellROut is ValueWithUnits,
                                      zWellTop is ValueWithUnits, zCollarTop is ValueWithUnits,
                                      tWall is ValueWithUnits, bandW is ValueWithUnits,
                                      jointClr is ValueWithUnits,
                                      addAntiWarpRib is boolean, addSeamInterlock is boolean,
                                      eyeletBoreDia is ValueWithUnits, eyeletWall is ValueWithUnits) returns Query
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

    // Original asymmetric bulkhead thicknesses (from Q1: Y=3.0 mm, X=2.0 mm, rotated 90 deg per quadrant)
    // + CW-male / CCW-female parity so every mated seam pairs one Male face with one Female face
    const tYOrig  = (xSign * ySign > 0) ? 3.0 * millimeter : 2.0 * millimeter;
    const tXOrig  = (xSign * ySign > 0) ? 2.0 * millimeter : 3.0 * millimeter;
    const isMaleY = (xSign * ySign > 0); // Q1/Q4 CW face on Y=0 -> Male; Q2/Q3 CCW -> Female
    const isMaleX = (xSign * ySign < 0); // Q2/Q3 CW face on X=0 -> Male; Q1/Q4 CCW -> Female

    const normLen = sqrt(1.0 + slopeRate * slopeRate);
    const cHullIn = 224.1426 + slopeRate * 122.7643;
    const cCut    = cHullIn - (bandW / millimeter) * normLen;
    const cBolt   = cHullIn - 9.0 * normLen; // 9.0 mm perpendicular from inner hull cone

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

    // Thicken original asymmetric bulkheads inward to symmetric tWall (preserves seam mating planes X=0, Y=0)
    qCut = thickenBulkheadFace(context, id + "thkY", qCut, vector(0, ySign, 0), tYOrig, tWall - tYOrig);
    qCut = thickenBulkheadFace(context, id + "thkX", qCut, vector(xSign, 0, 0), tXOrig, tWall - tXOrig);

    // 1B. Remove the old tiny Ø4.0 / Ø9.65 mm upper seam eyelets above outer cone (+0.05 mm offset avoids coplanar cone cut)
    const zEyeCutLo = 151.0 * millimeter;
    const zEyeCutHi = 167.0 * millimeter;
    const rEyeCutLo = (227.1048 - slopeRate * (151.0 - 124.4276)) * millimeter;
    const rEyeCutHi = (227.1048 - slopeRate * (167.0 - 124.4276)) * millimeter;
    var skCutOldEye = newSketchOnPlane(context, id + "skCutOldEye", { "sketchPlane" : xzPlane });
    skPolyline(skCutOldEye, "oe", {
        "points" : [
            vector(rEyeCutLo +  0.05 * millimeter, zEyeCutLo),
            vector(rEyeCutLo + 22.00 * millimeter, zEyeCutLo),
            vector(rEyeCutHi + 22.00 * millimeter, zEyeCutHi),
            vector(rEyeCutHi +  0.05 * millimeter, zEyeCutHi),
            vector(rEyeCutLo +  0.05 * millimeter, zEyeCutLo)
        ]
    });
    skSolve(skCutOldEye);
    opRevolve(context, id + "revCutOldEye", {
        "entities" : qSketchRegion(id + "skCutOldEye"),
        "axis" : zAxis,
        "angleForward" : 360 * degree
    });
    opDeleteBodies(context, id + "delSkCutOldEye", { "entities" : qCreatedBy(id + "skCutOldEye", EntityType.BODY) });
    qCut = doSubtract(context, id + "subOldEyelets", qCut, [qCreatedBy(id + "revCutOldEye", EntityType.BODY)]);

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

    const yStart = (ySign > 0) ? 0.0 * millimeter : -tWall;
    const xStart = (xSign > 0) ? 0.0 * millimeter : -tWall;

    // 4. Continuous 32.7-deg upper hull slope all the way to the collar (0.000 mm flat overhang -> 0% supports!)
    //    + vertical collar (R=110..113, Z=196.06/197.70..207.0)
    //    + symmetric full-slope upper seam closure webs (R=110..215, width bandW, thickness tWall)
    //    + 45-deg anti-warp L-flange rib + male trapezoidal seam tongue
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

        // Full-slope symmetric upper seam closure webs (R = 110.0..215.0 mm, exact thickness tWall, width bandW)
        const zCut110 = ((cCut - 110.0) / slopeRate) * millimeter;
        const zCut215 = ((cCut - 215.0) / slopeRate) * millimeter;
        const zIn215  = (122.7643 + (224.1426 - 215.0) / slopeRate) * millimeter;
        const zOut215 = (124.4276 + (227.1048 - 215.0) / slopeRate) * millimeter;
        const zMid215 = 0.5 * (zIn215 + zOut215);
        const zMidTop = 0.5 * (zInCollar + zOutCollar); // 196.877 mm dead-center of collar/cone junction
        const seamPts = [
            vector(110.0 * millimeter, zCut110),
            vector(215.0 * millimeter, zCut215),
            vector(215.0 * millimeter, zMid215),
            vector(111.5 * millimeter, zMidTop),
            vector(110.0 * millimeter, zInCollar),
            vector(110.0 * millimeter, zCut110)
        ];

        // Web along Y = 0 (symmetric thickness tWall)
        const yDirX = vector(xSign, 0, 0);
        const yNorm = vector(0, -xSign, 0);
        const plSeamY = plane(vector(0 * millimeter, yStart, 0 * millimeter), yNorm, yDirX);
        var skSy = newSketchOnPlane(context, id + "skSy", { "sketchPlane" : plSeamY });
        skPolyline(skSy, "sy", { "points" : seamPts });
        skSolve(skSy);
        opExtrude(context, id + "extSy", {
            "entities" : qSketchRegion(id + "skSy"),
            "direction" : vector(0, 1, 0),
            "endBound" : BoundingType.BLIND,
            "endDepth" : tWall
        });
        opDeleteBodies(context, id + "delSkSy", { "entities" : qCreatedBy(id + "skSy", EntityType.BODY) });
        addList = append(addList, qCreatedBy(id + "extSy", EntityType.BODY));

        // Web along X = 0 (symmetric thickness tWall)
        const xDirY = vector(0, ySign, 0);
        const xNorm = vector(ySign, 0, 0);
        const plSeamX = plane(vector(xStart, 0 * millimeter, 0 * millimeter), xNorm, xDirY);
        var skSx = newSketchOnPlane(context, id + "skSx", { "sketchPlane" : plSeamX });
        skPolyline(skSx, "sx", { "points" : seamPts });
        skSolve(skSx);
        opExtrude(context, id + "extSx", {
            "entities" : qSketchRegion(id + "skSx"),
            "direction" : vector(1, 0, 0),
            "endBound" : BoundingType.BLIND,
            "endDepth" : tWall
        });
        opDeleteBodies(context, id + "delSkSx", { "entities" : qCreatedBy(id + "skSx", EntityType.BODY) });
        addList = append(addList, qCreatedBy(id + "extSx", EntityType.BODY));

        // Plug old inner M4 seam bolt hole at (R=156.977, Z=146.113) (safe fallback across band widths)
        if (lift >= 8.0 * millimeter)
        {
            fCylinder(context, id + "plugOldY", {
                "bottomCenter" : vector(xSign * 156.977 * millimeter, yStart,         146.113 * millimeter),
                "topCenter"    : vector(xSign * 156.977 * millimeter, yStart + tWall, 146.113 * millimeter),
                "radius"       : 2.40 * millimeter
            });
            fCylinder(context, id + "plugOldX", {
                "bottomCenter" : vector(xStart,         ySign * 156.977 * millimeter, 146.113 * millimeter),
                "topCenter"    : vector(xStart + tWall, ySign * 156.977 * millimeter, 146.113 * millimeter),
                "radius"       : 2.40 * millimeter
            });
            addList = append(addList, qCreatedBy(id + "plugOldY", EntityType.BODY));
            addList = append(addList, qCreatedBy(id + "plugOldX", EntityType.BODY));
        }

        // 45-deg chamfered Anti-Warp L-Flange Rib along lower seam band edge (0% supports when printed upside-down)
        if (lift >= 8.0 * millimeter && addAntiWarpRib)
        {
            const ribW = 6.0 * millimeter;
            const ribH = 9.5 * millimeter;
            const ribPts = [
                vector(tWall - 0.5 * millimeter, 0.0 * millimeter),
                vector(tWall,                    0.0 * millimeter),
                vector(tWall + ribW,             ribW),
                vector(tWall + ribW,             ribH),
                vector(tWall - 0.5 * millimeter, ribH),
                vector(tWall - 0.5 * millimeter, 0.0 * millimeter)
            ];
            addList = append(addList, makeSlopedProfileLoft(context, id + "ribY", true,
                xSign, ySign, 110.0 * millimeter, 214.0 * millimeter, slopeRate, cCut, ribPts));
            addList = append(addList, makeSlopedProfileLoft(context, id + "ribX", false,
                xSign, ySign, 110.0 * millimeter, 214.0 * millimeter, slopeRate, cCut, ribPts));
        }

        // Male Trapezoidal Tongue (Macho, 0% supports) on CW mating face
        if (lift >= 8.0 * millimeter && addSeamInterlock)
        {
            const tDepth = 2.0 * millimeter;
            const dzClr  = jointClr * 1.45;
            const zT0    = 2.20 * millimeter + dzClr;
            const zT3    = 9.80 * millimeter - dzClr;
            const tonguePts = [
                vector( 0.5 * millimeter, zT0),
                vector( 0.0 * millimeter, zT0),
                vector(-tDepth,           zT0 + tDepth),
                vector(-tDepth,           zT3 - tDepth),
                vector( 0.0 * millimeter, zT3),
                vector( 0.5 * millimeter, zT3),
                vector( 0.5 * millimeter, zT0)
            ];
            if (isMaleY)
            {
                addList = append(addList, makeSlopedProfileLoft(context, id + "tongueY", true,
                    xSign, ySign, 113.5 * millimeter, 204.5 * millimeter, slopeRate, cCut, tonguePts));
            }
            if (isMaleX)
            {
                addList = append(addList, makeSlopedProfileLoft(context, id + "tongueX", false,
                    xSign, ySign, 113.5 * millimeter, 204.5 * millimeter, slopeRate, cCut, tonguePts));
            }
        }
    }

    // 4B. Upgraded symmetric upper seam eyelets (sized for 6 mm rope, default Ø8.0 bore / 5.0 wall -> Ø18.0 OD, 0% supports)
    const nOutR   = 0.540320;
    const nOutZ   = 0.841459;
    const cOut    = 227.1048 + slopeRate * 124.4276; // 420.8820
    const rBase   = 177.25;
    const zBase   = 124.4276 + (227.1048 - rBase) / slopeRate; // 156.4408
    const rBore   = eyeletBoreDia / 2;
    const rOuter  = rBore + eyeletWall;
    const hCenter = (rBore / millimeter) + 4.0;
    const rEyeC   = (rBase + hCenter * nOutR) * millimeter; // 181.573 mm
    const zEyeC   = (zBase + hCenter * nOutZ) * millimeter; // 163.172 mm

    const cos15     = 0.965926;
    const sin15     = 0.258819;
    const pTanLowR  = (rEyeC / millimeter) + (rOuter / millimeter) * cos15;
    const pTanLowZ  = (zEyeC / millimeter) - (rOuter / millimeter) * sin15;
    const sLow      = (pTanLowR + slopeRate * pTanLowZ - cOut) / (sin15 + slopeRate * cos15);
    const pConeLowR = pTanLowR - sLow * sin15;
    const pConeLowZ = pTanLowZ - sLow * cos15;
    const pRootLow  = vector(pConeLowR - 2.0 * nOutR, pConeLowZ - 2.0 * nOutZ) * millimeter;

    const invSq2   = 0.707107;
    const pTanUpR  = (rEyeC / millimeter) - (rOuter / millimeter) * invSq2;
    const pTanUpZ  = (zEyeC / millimeter) + (rOuter / millimeter) * invSq2;
    const sUp      = (pTanUpR + slopeRate * pTanUpZ - cOut) / (invSq2 * (1.0 + slopeRate));
    const pConeUpR = pTanUpR - sUp * invSq2;
    const pConeUpZ = pTanUpZ - sUp * invSq2;
    const pRootUp  = vector(pConeUpR - 2.0 * nOutR, pConeUpZ - 2.0 * nOutZ) * millimeter;

    const eyePts = [
        pRootLow,
        vector(pTanLowR, pTanLowZ) * millimeter,
        vector(rEyeC, zEyeC),
        vector(pTanUpR, pTanUpZ) * millimeter,
        pRootUp,
        pRootLow
    ];

    // Y-seam half-eyelet (Y in [yStart, yStart + tWall])
    const plEyeY = plane(vector(0 * millimeter, yStart, 0 * millimeter), vector(0, -xSign, 0), vector(xSign, 0, 0));
    var skEyeY = newSketchOnPlane(context, id + "skEyeY", { "sketchPlane" : plEyeY });
    skPolyline(skEyeY, "ey", { "points" : eyePts });
    skSolve(skEyeY);
    opExtrude(context, id + "extEyeY", {
        "entities" : qSketchRegion(id + "skEyeY"),
        "direction" : vector(0, 1, 0),
        "endBound" : BoundingType.BLIND,
        "endDepth" : tWall
    });
    opDeleteBodies(context, id + "delSkEyeY", { "entities" : qCreatedBy(id + "skEyeY", EntityType.BODY) });
    fCylinder(context, id + "tipEyeY", {
        "bottomCenter" : vector(xSign * rEyeC, yStart,         zEyeC),
        "topCenter"    : vector(xSign * rEyeC, yStart + tWall, zEyeC),
        "radius"       : rOuter
    });
    addList = append(addList, qCreatedBy(id + "extEyeY", EntityType.BODY));
    addList = append(addList, qCreatedBy(id + "tipEyeY", EntityType.BODY));

    // X-seam half-eyelet (X in [xStart, xStart + tWall])
    const plEyeX = plane(vector(xStart, 0 * millimeter, 0 * millimeter), vector(ySign, 0, 0), vector(0, ySign, 0));
    var skEyeX = newSketchOnPlane(context, id + "skEyeX", { "sketchPlane" : plEyeX });
    skPolyline(skEyeX, "ex", { "points" : eyePts });
    skSolve(skEyeX);
    opExtrude(context, id + "extEyeX", {
        "entities" : qSketchRegion(id + "skEyeX"),
        "direction" : vector(1, 0, 0),
        "endBound" : BoundingType.BLIND,
        "endDepth" : tWall
    });
    opDeleteBodies(context, id + "delSkEyeX", { "entities" : qCreatedBy(id + "skEyeX", EntityType.BODY) });
    fCylinder(context, id + "tipEyeX", {
        "bottomCenter" : vector(xStart,         ySign * rEyeC, zEyeC),
        "topCenter"    : vector(xStart + tWall, ySign * rEyeC, zEyeC),
        "radius"       : rOuter
    });
    addList = append(addList, qCreatedBy(id + "extEyeX", EntityType.BODY));
    addList = append(addList, qCreatedBy(id + "tipEyeX", EntityType.BODY));

    var merged = doUnion(context, id + "upgU", addList);

    // 5. Drill clean Ø 3.0 mm M3 mounting bore (25 mm deep) in the new boss + clear well bore
    //    + female trapezoidal seam groove (Femea, 0% supports) on CCW mating face
    //    + 2x concentric Ø 4.0 mm M4 seam bolt holes (R=119 mm near collar & R=160 mm)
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
        // Trim leftover bulkhead triangle from the original flat-roof cutout below the new sloped seam band
        const rCutBot    = 165.0;
        const zCutBot    = (cCut - rCutBot) / slopeRate;
        const rCutTop    = 108.0;
        const zCutTopRaw = (cCut - rCutTop) / slopeRate;
        const zRoofCap   = (zInCollar / millimeter) - 7.5;
        const zCutFloor  = 115.0;
        var cutPts = [];
        if (zCutTopRaw <= zRoofCap)
        {
            cutPts = [
                vector(rCutBot, zCutBot) * millimeter,
                vector(rCutTop, zCutTopRaw) * millimeter,
                vector(rCutTop, zCutFloor) * millimeter,
                vector(rCutBot, zCutFloor) * millimeter,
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
                vector(rCutTop, zCutFloor) * millimeter,
                vector(rCutBot, zCutFloor) * millimeter,
                vector(rCutBot, zCutBot) * millimeter
            ];
        }

        const plCutY = plane(vector(0 * millimeter, yStart - 1.5 * millimeter, 0 * millimeter), vector(0, -xSign, 0), vector(xSign, 0, 0));
        var skCutY = newSketchOnPlane(context, id + "skCutY", { "sketchPlane" : plCutY });
        skPolyline(skCutY, "cy", { "points" : cutPts });
        skSolve(skCutY);
        opExtrude(context, id + "extCutY", {
            "entities" : qSketchRegion(id + "skCutY"),
            "direction" : vector(0, 1, 0),
            "endBound" : BoundingType.BLIND,
            "endDepth" : tWall + 3.0 * millimeter
        });
        opDeleteBodies(context, id + "delSkCutY", { "entities" : qCreatedBy(id + "skCutY", EntityType.BODY) });
        finalCuts = append(finalCuts, qCreatedBy(id + "extCutY", EntityType.BODY));

        const plCutX = plane(vector(xStart - 1.5 * millimeter, 0 * millimeter, 0 * millimeter), vector(ySign, 0, 0), vector(0, ySign, 0));
        var skCutX = newSketchOnPlane(context, id + "skCutX", { "sketchPlane" : plCutX });
        skPolyline(skCutX, "cx", { "points" : cutPts });
        skSolve(skCutX);
        opExtrude(context, id + "extCutX", {
            "entities" : qSketchRegion(id + "skCutX"),
            "direction" : vector(1, 0, 0),
            "endBound" : BoundingType.BLIND,
            "endDepth" : tWall + 3.0 * millimeter
        });
        opDeleteBodies(context, id + "delSkCutX", { "entities" : qCreatedBy(id + "skCutX", EntityType.BODY) });
        finalCuts = append(finalCuts, qCreatedBy(id + "extCutX", EntityType.BODY));

        if (addSeamInterlock)
        {
            const gDepth = 2.0 * millimeter + jointClr;
            const zG0    = 2.20 * millimeter;
            const zG3    = 9.80 * millimeter;
            const groovePts = [
                vector(-0.5 * millimeter, zG0),
                vector( 0.0 * millimeter, zG0),
                vector( gDepth,           zG0 + gDepth),
                vector( gDepth,           zG3 - gDepth),
                vector( 0.0 * millimeter, zG3),
                vector(-0.5 * millimeter, zG3),
                vector(-0.5 * millimeter, zG0)
            ];
            if (!isMaleY)
            {
                finalCuts = append(finalCuts, makeSlopedProfileLoft(context, id + "grooveY", true,
                    xSign, ySign, 113.0 * millimeter, 205.0 * millimeter, slopeRate, cCut, groovePts));
            }
            if (!isMaleX)
            {
                finalCuts = append(finalCuts, makeSlopedProfileLoft(context, id + "grooveX", false,
                    xSign, ySign, 113.0 * millimeter, 205.0 * millimeter, slopeRate, cCut, groovePts));
            }
        }

        // 2x concentric Ø 4.0 mm M4 seam bolt holes along the upper sloped band (R=119 near collar & R=160)
        const boltRadii = [119.0 * millimeter, 160.0 * millimeter];
        for (var i = 0; i < size(boltRadii); i += 1)
        {
            const rB    = boltRadii[i];
            const zBolt = ((cBolt - (rB / millimeter)) / slopeRate) * millimeter;

            fCylinder(context, id + ("newM4Y" ~ i), {
                "bottomCenter" : vector(xSign * rB, yStart - 1.5 * millimeter,         zBolt),
                "topCenter"    : vector(xSign * rB, yStart + tWall + 1.5 * millimeter, zBolt),
                "radius"       : 2.00 * millimeter
            });
            fCylinder(context, id + ("newM4X" ~ i), {
                "bottomCenter" : vector(xStart - 1.5 * millimeter,         ySign * rB, zBolt),
                "topCenter"    : vector(xStart + tWall + 1.5 * millimeter, ySign * rB, zBolt),
                "radius"       : 2.00 * millimeter
            });
            finalCuts = append(finalCuts, qCreatedBy(id + ("newM4Y" ~ i), EntityType.BODY));
            finalCuts = append(finalCuts, qCreatedBy(id + ("newM4X" ~ i), EntityType.BODY));
        }
    }

    // 5B. Drill enlarged upper seam eyelet through-bores + 0.8 mm 45-deg outer rope-entry chamfers (mating planes stay flat)
    const yOuter = ySign * tWall;
    const xOuter = xSign * tWall;
    fCylinder(context, id + "eyeBoreY", {
        "bottomCenter" : vector(xSign * rEyeC, yStart - 1.5 * millimeter,         zEyeC),
        "topCenter"    : vector(xSign * rEyeC, yStart + tWall + 1.5 * millimeter, zEyeC),
        "radius"       : rBore
    });
    fCone(context, id + "eyeChY", {
        "bottomCenter" : vector(xSign * rEyeC, yOuter + ySign * 0.1 * millimeter, zEyeC),
        "topCenter"    : vector(xSign * rEyeC, yOuter - ySign * 0.8 * millimeter, zEyeC),
        "bottomRadius" : rBore + 0.9 * millimeter,
        "topRadius"    : rBore
    });
    fCylinder(context, id + "eyeBoreX", {
        "bottomCenter" : vector(xStart - 1.5 * millimeter,         ySign * rEyeC, zEyeC),
        "topCenter"    : vector(xStart + tWall + 1.5 * millimeter, ySign * rEyeC, zEyeC),
        "radius"       : rBore
    });
    fCone(context, id + "eyeChX", {
        "bottomCenter" : vector(xOuter + xSign * 0.1 * millimeter, ySign * rEyeC, zEyeC),
        "topCenter"    : vector(xOuter - xSign * 0.8 * millimeter, ySign * rEyeC, zEyeC),
        "bottomRadius" : rBore + 0.9 * millimeter,
        "topRadius"    : rBore
    });
    finalCuts = append(finalCuts, qCreatedBy(id + "eyeBoreY", EntityType.BODY));
    finalCuts = append(finalCuts, qCreatedBy(id + "eyeChY", EntityType.BODY));
    finalCuts = append(finalCuts, qCreatedBy(id + "eyeBoreX", EntityType.BODY));
    finalCuts = append(finalCuts, qCreatedBy(id + "eyeChX", EntityType.BODY));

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

    // Wide 80 mm openings on all 4 walls flush to bed (z = 0 mm, R=2 mm base fillet)
    // Allows 05_Gaveta_Bateria (42.5 mm wide incl. pinch pads, +/-15 mm off-center, bottom at z=3.2 mm)
    // to open unobstructed in any of the 4 case orientations while keeping solid 14.2 mm inner corner L-brackets
    var openWallsY = makeRoundedBoxY(context, id + "openWallsY",
        -40.0 * millimeter, 40.0 * millimeter,
        -outerHalf - 2.0 * millimeter, outerHalf + 2.0 * millimeter,
        zBedTop, zWallTop + 4.0 * millimeter,
        2.0 * millimeter);

    var openWallsX = makeRoundedBoxX(context, id + "openWallsX",
        -outerHalf - 2.0 * millimeter, outerHalf + 2.0 * millimeter,
        -40.0 * millimeter, 40.0 * millimeter,
        zBedTop, zWallTop + 4.0 * millimeter,
        2.0 * millimeter);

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
        openWallsY,
        openWallsX,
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
 * 2B. Waterproof RP-SMA LoRa Antenna Bulkhead Boss (ANT-433-CW-QW 173 mm)
 * Mounts on the 32.7 deg upper hull slope (0% supports when printed upside-down):
 *   - Ø 23.0 mm boss -> 1.0 mm 45 deg top bevel -> Ø 21.0 mm flat sealing deck (ANT-433-CW-QW base Ø 14.5 mm)
 *   - Inner cone trimmed flush (0% ceiling overhang inside hull)
 *   - Internal Ø 14.5 mm nut/washer counterbore + 2-step sequential bridge (0.25 + 0.25 mm) -> D-flat RP-SMA bore
 * ------------------------------------------------------------------------- */
function addLoraAntennaBoss(context is Context, id is Id, qQuad is Query,
                            rAnt is ValueWithUnits, angAnt is ValueWithUnits,
                            boreDia is ValueWithUnits) returns Query
{
    const zAxis     = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));
    const slopeRate = 1.557349;
    const rBoss     = 11.5 * millimeter;
    const rUphill   = rAnt - rBoss;
    const rDownhill = rAnt + rBoss;

    const zOutUphill   = (124.4276 + (227.1048 - (rUphill / millimeter)) / slopeRate) * millimeter;
    const zOutDownhill = (124.4276 + (227.1048 - (rDownhill / millimeter)) / slopeRate) * millimeter;
    const zTop         = zOutUphill + 2.0 * millimeter;
    const zSeat        = zTop - 4.0 * millimeter; // 4.0 mm clamping diaphragm for RP-SMA bulkhead nut/washer

    const cx = rAnt * cos(angAnt);
    const cy = rAnt * sin(angAnt);

    // Outer boss cylinder + 1.0 mm 45 deg top bevel
    fCylinder(context, id + "bossCyl", {
        "bottomCenter" : vector(cx, cy, zOutDownhill - 10.0 * millimeter),
        "topCenter"    : vector(cx, cy, zTop - 1.0 * millimeter),
        "radius"       : rBoss
    });
    fCone(context, id + "bossBevel", {
        "bottomCenter" : vector(cx, cy, zTop - 1.0 * millimeter),
        "topCenter"    : vector(cx, cy, zTop),
        "bottomRadius" : rBoss,
        "topRadius"    : rBoss - 1.0 * millimeter
    });
    var bossRaw = doUnion(context, id + "bossU", [
        qCreatedBy(id + "bossCyl", EntityType.BODY),
        qCreatedBy(id + "bossBevel", EntityType.BODY)
    ]);

    // Trim boss cleanly flush with the 32.7 deg inner hull cone (0% overhang inside hull)
    fCone(context, id + "innerCone", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, 122.7643 * millimeter),
        "topCenter"    : vector(0 * millimeter, 0 * millimeter, 196.0572 * millimeter),
        "bottomRadius" : 224.1426 * millimeter,
        "topRadius"    : 110.0000 * millimeter
    });
    var bossTrimmed = doSubtract(context, id + "bossTrim", bossRaw, [
        qCreatedBy(id + "innerCone", EntityType.BODY)
    ]);
    var qWithBoss = doUnion(context, id + "mergeAntBoss", [qQuad, bossTrimmed]);

    // Local tools centered at (0, 0), transformed to (cx, cy) aligned with radial angAnt
    const rBore = boreDia / 2;
    const xFlat = (boreDia - 0.65 * millimeter) - rBore;

    // 1) Internal Ø 14.5 mm nut/washer counterbore up to flat horizontal zSeat
    fCylinder(context, id + "cbore", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zSeat - 25.0 * millimeter),
        "topCenter"    : vector(0 * millimeter, 0 * millimeter, zSeat),
        "radius"       : 7.25 * millimeter
    });
    // 2) 2-step sequential bridge (0.25 + 0.25 mm) for 0%-support upside-down printing
    fCuboid(context, id + "bridge1", {
        "corner1" : vector(-7.25 * millimeter, -rBore, zSeat),
        "corner2" : vector( 7.25 * millimeter,  rBore, zSeat + 0.25 * millimeter)
    });
    fCuboid(context, id + "bridge2", {
        "corner1" : vector(-xFlat, -rBore, zSeat + 0.25 * millimeter),
        "corner2" : vector( rBore,  rBore, zSeat + 0.50 * millimeter)
    });
    // 3) D-flat RP-SMA anti-rotation bore through top clamping wall
    fCylinder(context, id + "boreCyl", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zSeat + 0.50 * millimeter),
        "topCenter"    : vector(0 * millimeter, 0 * millimeter, zTop + 2.0 * millimeter),
        "radius"       : rBore
    });
    fCuboid(context, id + "boreFlatTrim", {
        "corner1" : vector(-rBore - 2.0 * millimeter, -rBore - 2.0 * millimeter, zSeat),
        "corner2" : vector(-xFlat, rBore + 2.0 * millimeter, zTop + 3.0 * millimeter)
    });
    var dFlatBore = doSubtract(context, id + "dFlatSub",
        qCreatedBy(id + "boreCyl", EntityType.BODY),
        [qCreatedBy(id + "boreFlatTrim", EntityType.BODY)]);

    var antTools = qUnion([
        qCreatedBy(id + "cbore", EntityType.BODY),
        qCreatedBy(id + "bridge1", EntityType.BODY),
        qCreatedBy(id + "bridge2", EntityType.BODY),
        dFlatBore
    ]);
    const antXform = transform(vector(cx, cy, 0 * millimeter)) * rotationAround(zAxis, angAnt);
    opTransform(context, id + "placeAntTools", {
        "bodies"    : antTools,
        "transform" : antXform
    });

    var qFinal = doSubtract(context, id + "cutAntBore", qWithBoss, [antTools]);
    addNamedMC(context, id + "mcAnt", qFinal,
        coordSystem(vector(cx, cy, zTop), vector(cos(angAnt), sin(angAnt), 0), vector(0, 0, 1)),
        "MC_Antena_LoRa");
    return qFinal;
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
 * 7. Reference Hardware (Carrier V1 Box, LoRa Antenna, Carbon Tube, MR60-M, MG996R, M3 Adjust Screws)
 * ------------------------------------------------------------------------- */
function buildReferenceHardware(context is Context, id is Id,
                                xs is ValueWithUnits, ys is ValueWithUnits,
                                servoFrame is Transform, servoSledFrame is Transform,
                                meshOffset is ValueWithUnits, skipElectronicsBox is boolean,
                                antennaQuad is AntennaMountQuad, antRadius is ValueWithUnits)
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

    // 1B. REF_Antena_LoRa_433 (TE Connectivity ANT-433-CW-QW 173.0 mm straight RP-SMA whip)
    if (!skipElectronicsBox && antennaQuad != AntennaMountQuad.NONE)
    {
        const angAnt = (antennaQuad == AntennaMountQuad.Q1_ELECTRONICS) ? (45 * degree) : (135 * degree);
        const zTop   = (124.4276 + (227.1048 - ((antRadius - 11.5 * millimeter) / millimeter)) / 1.557349) * millimeter + 2.0 * millimeter;
        const cxAnt  = antRadius * cos(angAnt);
        const cyAnt  = antRadius * sin(angAnt);

        var skAnt = newSketchOnPlane(context, id + "skAnt", {
            "sketchPlane" : plane(vector(cxAnt, cyAnt, 0 * millimeter), vector(0, -1, 0), vector(1, 0, 0))
        });
        skPolyline(skAnt, "antProfile", {
            "points" : [
                vector(0.00 * millimeter, zTop),
                vector(7.25 * millimeter, zTop),
                vector(7.25 * millimeter, zTop + 4.50 * millimeter),
                vector(6.90 * millimeter, zTop + 11.73 * millimeter),
                vector(3.00 * millimeter, zTop + 52.00 * millimeter),
                vector(3.00 * millimeter, zTop + 159.10 * millimeter),
                vector(3.90 * millimeter, zTop + 160.00 * millimeter),
                vector(3.90 * millimeter, zTop + 172.00 * millimeter),
                vector(3.55 * millimeter, zTop + 172.48 * millimeter),
                vector(0.00 * millimeter, zTop + 173.00 * millimeter),
                vector(0.00 * millimeter, zTop)
            ]
        });
        skSolve(skAnt);
        opRevolve(context, id + "revAnt", {
            "entities"     : qSketchRegion(id + "skAnt"),
            "axis"         : line(vector(cxAnt, cyAnt, 0 * millimeter), vector(0, 0, 1)),
            "angleForward" : 360 * degree
        });
        opDeleteBodies(context, id + "delSkAnt", {
            "entities" : qCreatedBy(id + "skAnt", EntityType.BODY)
        });
        nameAndColor(context, qCreatedBy(id + "revAnt", EntityType.BODY),
            "REF_Antena_LoRa_433", color(0.12, 0.12, 0.14));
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
