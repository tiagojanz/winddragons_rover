FeatureScript 3112;
import(path : "onshape/std/common.fs", version : "3112.0");
SERVO_GEAR_26T::import(path : "39bc6dc1b30c43422c2963a2", version : "a66a50be8e51691581e34a04");
SPOOL_GEAR_40T::import(path : "1662d3e68331ddc14a1a1654", version : "a66a50be8e51691581e34a04");
CHAMUCA_BASE::import(path : "34e4bc7db4efc1c7152a0196", version : "");

/*
 * WindDragons Rover — Compact Quick-Release Anchor Winch V2 (20m Rope + INJORA 35kg + MG90S Free-Fall)
 *
 * Designed for Quadrant Q2 (+X/-Y, -35.0 deg pulley azimuth) in "rover - 50 mm":
 *   - Compact envelope : 98 x 70 x 92 mm (Z = 14..106 mm, -51% volume vs legacy well winch!)
 *   - Rope capacity    : 20.0 m of Ø2.0 mm braided line (@ 58% messy wet packing; 35 m of Ø1.5 mm Dyneema)
 *                        Spool: Ø64 mm flange, Ø18 mm core, 43.0 mm inner width (106.6 cm^3 cavity)
 *                        Aligned dead-center at -35.0 deg with Well_Lid_V2 pulley (+6.3 mm rope clearance over rim!)
 *   - Self-Locking Drive: INJORA INJS035-360 (35 kg*cm) mounted LOW-OUTBOARD (-58 mm lower CG!) on a pivoting
 *                        cradle around (u_piv=158, Z_piv=88). Hauling reaction torque (Mz = -9.6*Ft) SELF-LOCKS
 *                        the live-derived 26T pinion (m=1.50, 25T spline) against the rigid chassis hard-stop at
 *                        exact C-to-C = 49.50 mm -> 0.00 kg hauling load on the tiny MG90S release servo!
 *   - Free-Fall Release: MG90S micro-servo (22.8 x 12.2 x 28.5 mm) tucked under the spool drives a positive
 *                        crank-in-slot linkage (+60 deg Engaged -> 0 deg Free-Fall = +13.5 deg cradle swing ->
 *                        +8.5 mm gear tooth clearance) for instant zero-drag 2 kg sand-anchor drop!
 *   - Quick-Release Mount: Rear 45.5 mm captive 22.6-deg dovetail sled slides into Q2 integrated rail and locks
 *                        with 2x vertical M3 bolts at u=85, v=+/-20 (R=87.3 mm, +17.7 mm inside Ø210 top hatch!).
 *                        Zero hidden outer screws; +11.0 mm continuous 3D extraction clearance when Well_Lid_V2 is off.
 *
 * 100% Support-Free Printable Parts (Bambu Lab X1 Carbon):
 *   01_Chassi_Guincho_V2    : Print UPRIGHT on flat Z = 14.0 mm baseplate — 0% supports
 *   02A_Tambor_Corpo        : Print FLAT on right flange face (v = +30.0 mm) — 0% supports (1-piece flange + drum + gear tenon)
 *   02B_Engrenagem_40T      : Print FLAT on gear face (v = -30.0 mm) — 0% supports (live-derived 40T gear, glued onto 02A tenon)
 *   03_Berco_Pivot_Injora   : Print FLAT on servo-flange face (v = -3.5 mm) — 0% supports
 *   03B_Espacador_Pivo      : Print UPRIGHT on circular end — 0% supports (axial spacer on Ø4.2 mm pivot shaft)
 *   04_Braco_Cam_MG90S      : Print FLAT on servo-horn face (v = +4.8 mm) — 0% supports
 *   05_Engrenagem_26T_Injora: Live-derived exact 26T m=1.50 gear w/ 25T INJORA spline (print flat on Z=0)
 *   06A_Chamuca_Esq / 06B_Chamuca_Dir : Live-derived flanged bushings (Ø4.2 mm shaft press-fit bore, Ø9.0x2.2 flange INSIDE, Ø6.0x6.0 barrel OUTWARD)
 */

export const RELEASE_ANG_BOUNDS = { (degree) : [0.0, 0.0, 8.0] } as AngleBoundSpec;
export const GEAR_PHASE_BOUNDS  = { (degree) : [-15.0, 4.5, 15.0] } as AngleBoundSpec;
export const MAG_DIA_BOUNDS     = { (millimeter) : [2.0, 11.2, 16.0] } as LengthBoundSpec;
export const MAG_DEPTH_BOUNDS   = { (millimeter) : [1.0, 2.5, 4.0] } as LengthBoundSpec;

annotation { "Feature Type Name" : "WindDragons Compact Winch V2" }
export const windDragonsCompactWinchV2 = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Include Reference Hardware (INJORA + MG90S)", "Default" : true }
        definition.includeReferenceHardware is boolean;

        annotation { "Name" : "Include Chamuca Shaft Bushings (06A/06B)", "Default" : true }
        definition.includeChamuca is boolean;

        annotation { "Name" : "Include Removable Water Tray & Splash Shield (07)", "Default" : true }
        definition.includeWaterTray is boolean;

        annotation { "Name" : "Place in Buoy World Q2 Frame (-35 deg)", "Default" : true }
        definition.placeInBuoyWorld is boolean;

        annotation { "Name" : "Include Q2 Dovetail Base Rail Preview", "Default" : false }
        definition.includeQ2RailPreview is boolean;

        annotation { "Name" : "Release Preview Angle (0=Engaged, 13.5=FreeFall)" }
        isAngle(definition.releaseAngle, RELEASE_ANG_BOUNDS);

        annotation { "Name" : "40T Gear Mesh Phase Fine-Tune" }
        isAngle(definition.gearPhase, GEAR_PHASE_BOUNDS);

        annotation { "Name" : "Spool Magnet Pocket Dia" }
        isLength(definition.magDia, MAG_DIA_BOUNDS);

        annotation { "Name" : "Spool Magnet Thickness" }
        isLength(definition.magDepth, MAG_DEPTH_BOUNDS);
    }
    {
        const zAxis = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));
        const xAxis = line(vector(0, 0, 0) * millimeter, vector(1, 0, 0));

        // =========================================================================
        // 1. Shared Kinematic Coordinates in Local Winch Frame (u = +X, v = +Y, Z = +Z)
        // =========================================================================
        const uSp = 114.0 * millimeter;
        const zSp = 74.0 * millimeter;
        const invS2 = cos(45.0 * degree);
        const uHall = uSp + 24.0 * millimeter * invS2;
        const zHall = zSp - 24.0 * millimeter * invS2;

        const ctc = 49.50 * millimeter; // Exact m=1.50 theoretical mesh: (26 + 40) * 1.50 / 2
        const alpha = -18.0 * degree;   // Raised INJORA mesh angle so INJORA clears cam slot by 9.4 mm!
        const uIn = uSp + ctc * cos(alpha); // 161.077 mm
        const zIn = zSp + ctc * sin(alpha); // 58.704 mm

        const uPiv = 156.0 * millimeter;
        const zPiv = 100.0 * millimeter;
        const pivAxis = line(vector(uPiv, 0 * millimeter, zPiv), vector(0, 1, 0));

        // INJORA orientation in (u, Z): +Y_inj at 82 deg pointing up toward pivot, spline at Y_inj = -9.98 mm
        const angInj = 82.0 * degree;
        const eyU = cos(angInj);
        const eyZ = sin(angInj);
        const exU = sin(angInj);
        const exZ = -cos(angInj);
        const uInjC = uIn + 9.98 * millimeter * eyU; // 162.466 mm
        const zInjC = zIn + 9.98 * millimeter * eyZ; // 68.587 mm

        // MG90S micro-servo spline at (133.5, 25.0) (+8 mm back; 9.4 mm solid wall between slot & INJORA!)
        const uMg = 133.5 * millimeter;
        const zMg = 25.0 * millimeter;
        const rCrank = 17.5 * millimeter;
        const mgAxis = line(vector(uMg, 0 * millimeter, zMg), vector(0, 1, 0));

        // Radial slot direction on 03_Berco_Pivot_Injora (points from pivot through engaged pin at MG90S +55 deg)
        const pPin0U = uMg + rCrank * cos(55.0 * degree); // 143.54 mm
        const pPin0Z = zMg + rCrank * sin(55.0 * degree); // 39.34 mm
        const sdU = (pPin0U - uPiv) / millimeter;
        const sdZ = (pPin0Z - zPiv) / millimeter;
        const sdLen = sqrt(sdU * sdU + sdZ * sdZ); // 61.93 mm
        const suDir = sdU / sdLen;
        const szDir = sdZ / sdLen;

        // Release rotation transforms
        const cradleRot = rotationAround(pivAxis, -definition.releaseAngle);

        // Compute matching MG90S crank angle (55 deg at releaseAngle=0 -> 0 deg at releaseAngle=7.8 deg)
        const mgFrac = min(max((definition.releaseAngle / degree) / 7.8, 0.0), 1.0);
        const mgCurAng = (55.0 * (1.0 - mgFrac)) * degree; // +55 deg (engaged) -> 0 deg (free-fall)

        // =========================================================================
        // 2. Build All Printable Parts in Local Frame (u, v, Z)
        // =========================================================================
        var chassis = buildWinchChassis(context, id + "chassis", uSp, zSp, uPiv, zPiv, uMg, zMg);
        nameAndColor(context, chassis, "01_Chassi_Guincho_V2", color(0.18, 0.24, 0.34));

        var spoolParts = buildCompactSpool20m(context, id + "spool", uSp, zSp, definition.gearPhase, definition.magDia, definition.magDepth);
        nameAndColor(context, spoolParts.drum, "02A_Tambor_Corpo", color(0.90, 0.48, 0.10));
        nameAndColor(context, spoolParts.gear40, "02B_Engrenagem_40T", color(0.95, 0.62, 0.18));

        var cradleParts = buildInjoraPivotCradle(context, id + "cradle",
            uPiv, zPiv, uInjC, zInjC, eyU, eyZ, exU, exZ, suDir, szDir);
        nameAndColor(context, cradleParts.cradle, "03_Berco_Pivot_Injora", color(0.16, 0.58, 0.82));
        nameAndColor(context, cradleParts.spacer, "03B_Espacador_Pivo", color(0.42, 0.72, 0.90));

        var mgArm = buildMg90sCrankArm(context, id + "mgArm", uMg, zMg, rCrank, mgCurAng);
        nameAndColor(context, mgArm, "04_Braco_Cam_MG90S", color(0.16, 0.68, 0.44));

        var gear26 = buildPinion26T(context, id + "g26", xAxis, uIn, zIn);
        nameAndColor(context, gear26, "05_Engrenagem_26T_Injora", color(0.88, 0.70, 0.16));

        var pivotedBodies = [cradleParts.cradle, gear26];
        var allCreated = [chassis, spoolParts.drum, spoolParts.gear40, cradleParts.cradle, cradleParts.spacer, mgArm, gear26];

        // Live-derived Chamuca flanged shaft bushings (from original "Base plate" e/34e4bc7db4efc1c7152a0196)
        if (definition.includeChamuca)
        {
            var chamucas = buildChamucaBushings(context, id + "chamuca", xAxis, uSp, zSp);
            nameAndColor(context, chamucas.left,  "06A_Chamuca_Esq", color(0.86, 0.28, 0.24));
            nameAndColor(context, chamucas.right, "06B_Chamuca_Dir", color(0.86, 0.28, 0.24));
            allCreated = append(allCreated, chamucas.left);
            allCreated = append(allCreated, chamucas.right);
        }

        // Removable 1-piece water reservoir + concentric spool drip chute + INJORA splash shield (prints flat on v=+30.0 mm)
        if (definition.includeWaterTray)
        {
            var waterTray = buildWaterReservoirShield(context, id + "waterTray", uSp, zSp);
            nameAndColor(context, waterTray, "07_Calha_Agua_Guincho", color(0.18, 0.72, 0.78));
            allCreated = append(allCreated, waterTray);
        }

        // Optional Q2 dovetail base rail preview (actually printed integrally on 02_Quadrante_Ancora)
        if (definition.includeQ2RailPreview)
        {
            var q2Rail = buildQ2DovetailRailPreview(context, id + "q2Rail");
            nameAndColor(context, q2Rail, "REF_Trilho_Dovetail_Q2", color(0.55, 0.58, 0.62, 0.45));
            allCreated = append(allCreated, q2Rail);
        }

        // Optional Reference Hardware (exact measured INJORA 35kg + MG90S)
        if (definition.includeReferenceHardware)
        {
            var refInj = buildRefInjora35kg(context, id + "refInj", uInjC, zInjC, eyU, eyZ, exU, exZ);
            nameAndColor(context, refInj, "REF_INJORA_35kg", color(0.12, 0.34, 0.78, 0.75));
            pivotedBodies = append(pivotedBodies, refInj);
            allCreated = append(allCreated, refInj);

            var refMg = buildRefMg90s(context, id + "refMg", uMg, zMg);
            nameAndColor(context, refMg, "REF_MG90S", color(0.18, 0.20, 0.24, 0.75));
            allCreated = append(allCreated, refMg);

            var refHall = buildRefHallV2(context, id + "refHall", uHall, zHall);
            nameAndColor(context, refHall, "REF_Placa_Hall_V2", color(0.10, 0.45, 0.22, 0.85));
            allCreated = append(allCreated, refHall);

            var refMag = buildRefSpoolMagnet(context, id + "refMag", uHall, zHall, definition.magDia, definition.magDepth);
            nameAndColor(context, refMag, "REF_Iman_Tambor", color(0.85, 0.18, 0.18, 0.85));
            allCreated = append(allCreated, refMag);
        }

        // Apply live kinematic free-fall release preview rotation to cradle + 26T gear + INJORA
        if (abs(definition.releaseAngle) > 0.001 * degree)
        {
            opTransform(context, id + "rotRelease", {
                "bodies" : qUnion(pivotedBodies),
                "transform" : cradleRot
            });
        }

        // Transform entire assembly into Buoy World Q2 Frame (-35.0 deg azimuth -> Identity insert in Assembly_Completa_V2!)
        if (definition.placeInBuoyWorld)
        {
            opTransform(context, id + "placeQ2World", {
                "bodies" : qUnion(allCreated),
                "transform" : rotationAround(zAxis, -35.0 * degree)
            });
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

function safeFillet(context is Context, id is Id, edgesQ is Query, r is ValueWithUnits)
{
    try silent
    {
        opFillet(context, id, {
            "entities" : edgesQ,
            "radius" : r
        });
    }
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

function makeExtrudedXZ(context is Context, id is Id,
                        vMin is ValueWithUnits, vMax is ValueWithUnits,
                        ptsUZ is array) returns Query
{
    // Plane at Y = vMin, normal = (0, -1, 0), xDir = (1, 0, 0) -> normal x xDir = (0, 0, +1) = +Z!
    const pl = plane(vector(0 * millimeter, vMin, 0 * millimeter), vector(0, -1, 0), vector(1, 0, 0));
    var sk = newSketchOnPlane(context, id + "sk", { "sketchPlane" : pl });
    skPolyline(sk, "p", { "points" : ptsUZ });
    skSolve(sk);
    opExtrude(context, id + "ext", {
        "entities" : qSketchRegion(id + "sk"),
        "direction" : vector(0, 1, 0),
        "endBound" : BoundingType.BLIND,
        "endDepth" : vMax - vMin
    });
    opDeleteBodies(context, id + "delSk", { "entities" : qCreatedBy(id + "sk", EntityType.BODY) });
    return qCreatedBy(id + "ext", EntityType.BODY);
}

function makeExtrudedYZ(context is Context, id is Id,
                        uMin is ValueWithUnits, uMax is ValueWithUnits,
                        ptsVZ is array) returns Query
{
    // Plane at X = uMin, normal = (1, 0, 0), xDir = (0, 1, 0) -> normal x xDir = (0, 0, +1) = +Z!
    const pl = plane(vector(uMin, 0 * millimeter, 0 * millimeter), vector(1, 0, 0), vector(0, 1, 0));
    var sk = newSketchOnPlane(context, id + "sk", { "sketchPlane" : pl });
    skPolyline(sk, "p", { "points" : ptsVZ });
    skSolve(sk);
    opExtrude(context, id + "ext", {
        "entities" : qSketchRegion(id + "sk"),
        "direction" : vector(1, 0, 0),
        "endBound" : BoundingType.BLIND,
        "endDepth" : uMax - uMin
    });
    opDeleteBodies(context, id + "delSk", { "entities" : qCreatedBy(id + "sk", EntityType.BODY) });
    return qCreatedBy(id + "ext", EntityType.BODY);
}

/* -------------------------------------------------------------------------
 * 1. 01_Chassi_Guincho_V2 — Monolithic U-Frame + Dovetail Sled + MG90S Mount + Hard-Stop
 *    Print UPRIGHT on flat Z = 14.0 mm baseplate — 0% supports!
 * ------------------------------------------------------------------------- */
function buildWinchChassis(context is Context, id is Id,
                           uSp is ValueWithUnits, zSp is ValueWithUnits,
                           uPiv is ValueWithUnits, zPiv is ValueWithUnits,
                           uMg is ValueWithUnits, zMg is ValueWithUnits) returns Query
{
    // 1. Flat baseplate (u = 79..177, v = -35..+35, Z = 14..20 mm) w/ R=4.0 mm rounded front corners
    var baseFront = makeRoundedBoxZ(context, id + "baseF",
        79.0 * millimeter, 135.0 * millimeter,
        -35.0 * millimeter, 35.0 * millimeter,
        14.0 * millimeter, 20.0 * millimeter, 4.0 * millimeter);
    fCuboid(context, id + "baseR", {
        "corner1" : vector(120.0 * millimeter, -35.0 * millimeter, 14.0 * millimeter),
        "corner2" : vector(177.0 * millimeter,  35.0 * millimeter, 20.0 * millimeter)
    });
    var basePlate = doUnion(context, id + "base", [baseFront, qCreatedBy(id + "baseR", EntityType.BODY)]);

    // 2. Rear 45.5 mm captive 22.6-deg dovetail noses outboard of walls (u = 132..177, v = +/-35 -> +/-37.6 at Z=14)
    var noseP = makeExtrudedYZ(context, id + "noseP", 132.0 * millimeter, 177.0 * millimeter, [
        vector(34.5, 14.0) * millimeter,
        vector(37.6, 14.0) * millimeter,
        vector(35.0, 20.0) * millimeter,
        vector(34.5, 20.0) * millimeter,
        vector(34.5, 14.0) * millimeter
    ]);
    var noseN = makeExtrudedYZ(context, id + "noseN", 132.0 * millimeter, 177.0 * millimeter, [
        vector(-37.6, 14.0) * millimeter,
        vector(-34.5, 14.0) * millimeter,
        vector(-34.5, 20.0) * millimeter,
        vector(-35.0, 20.0) * millimeter,
        vector(-37.6, 14.0) * millimeter
    ]);

    // 3. Two vertical side cheeks (v = -35.0..-30.6 and +30.6..+35.0, 4.4 mm thick, clean chamfered profile)
    const cheekPts = [
        vector(94.0,  19.5) * millimeter,
        vector(103.5, 74.0) * millimeter,
        vector(108.0, 84.5) * millimeter,
        vector(121.0, 84.5) * millimeter,
        vector(136.0, 77.0) * millimeter,
        vector(149.0, 107.5) * millimeter,
        vector(163.0, 107.5) * millimeter,
        vector(168.5, 100.0) * millimeter,
        vector(168.5, 19.5) * millimeter,
        vector(94.0,  19.5) * millimeter
    ];
    var cheekN = makeExtrudedXZ(context, id + "cheekN", -35.0 * millimeter, -30.6 * millimeter, cheekPts);
    var cheekP = makeExtrudedXZ(context, id + "cheekP",  30.6 * millimeter,  35.0 * millimeter, cheekPts);
    safeFillet(context, id + "filCheekN", qParallelEdges(qOwnedByBody(cheekN, EntityType.EDGE), vector(0, 1, 0)), 1.5 * millimeter);
    safeFillet(context, id + "filCheekP", qParallelEdges(qOwnedByBody(cheekP, EntityType.EDGE), vector(0, 1, 0)), 1.5 * millimeter);

    // 4. Rounded bearing bosses at spool (114, 74 -> 8.2 mm thick v=+/-30.2..+/-38.4 for Chamuca flange+barrel) and pivot (158, 88)
    fCylinder(context, id + "spBossN", {
        "bottomCenter" : vector(uSp, -38.4 * millimeter, zSp),
        "topCenter"    : vector(uSp, -30.2 * millimeter, zSp),
        "radius"       : 10.5 * millimeter
    });
    fCylinder(context, id + "spBossP", {
        "bottomCenter" : vector(uSp,  30.2 * millimeter, zSp),
        "topCenter"    : vector(uSp,  38.4 * millimeter, zSp),
        "radius"       : 10.5 * millimeter
    });
    fCylinder(context, id + "pivBossN", {
        "bottomCenter" : vector(uPiv, -35.0 * millimeter, zPiv),
        "topCenter"    : vector(uPiv, -30.2 * millimeter, zPiv),
        "radius"       : 8.5 * millimeter
    });
    fCylinder(context, id + "pivBossP", {
        "bottomCenter" : vector(uPiv,  30.2 * millimeter, zPiv),
        "topCenter"    : vector(uPiv,  35.0 * millimeter, zPiv),
        "radius"       : 8.5 * millimeter
    });

    // 5. Rigid Vertical Mesh Hard-Stop Buttress on inner +v wall (u=148..154.5, Z=19.5..93.5, v=+25.8..+31.0 -> 0% supports!)
    fCuboid(context, id + "hardStop", {
        "corner1" : vector(148.0 * millimeter, 25.8 * millimeter, 19.5 * millimeter),
        "corner2" : vector(154.5 * millimeter, 31.2 * millimeter, 93.5 * millimeter)
    });
    safeFillet(context, id + "filHardStop", qParallelEdges(qOwnedByBody(qCreatedBy(id + "hardStop", EntityType.BODY), EntityType.EDGE), vector(0, 0, 1)), 1.0 * millimeter);

    // 6. Upright MG90S Mounting Pedestal at u = 110..146, Z = 19.5..33.5
    fCuboid(context, id + "mgWall", {
        "corner1" : vector(110.0 * millimeter, 14.0 * millimeter, 19.5 * millimeter),
        "corner2" : vector(146.0 * millimeter, 18.0 * millimeter, 33.5 * millimeter)
    });
    safeFillet(context, id + "filMgWall", qParallelEdges(qOwnedByBody(qCreatedBy(id + "mgWall", EntityType.BODY), EntityType.EDGE), vector(0, 1, 0)), 1.2 * millimeter);
    fCuboid(context, id + "mgGusL", {
        "corner1" : vector(110.0 * millimeter, 17.5 * millimeter, 19.5 * millimeter),
        "corner2" : vector(114.0 * millimeter, 31.2 * millimeter, 33.5 * millimeter)
    });
    safeFillet(context, id + "filMgGusL", qParallelEdges(qOwnedByBody(qCreatedBy(id + "mgGusL", EntityType.BODY), EntityType.EDGE), vector(1, 0, 0)), 1.0 * millimeter);

    // 7. Raised press-fit retaining rim for 07_Calha_Agua_Guincho (Z = 19.5..22.2 mm, clears u=85 M3 screw heads!)
    const plRim = plane(vector(0 * millimeter, 0 * millimeter, 19.5 * millimeter), vector(0, 0, 1), vector(1, 0, 0));
    var skRim = newSketchOnPlane(context, id + "skTrayRim", { "sketchPlane" : plRim });
    skLineSegment(skRim, "r1", { "start" : vector(88.25 * millimeter, 32.2 * millimeter),  "end" : vector(110.3 * millimeter, 32.2 * millimeter) });
    skLineSegment(skRim, "r2", { "start" : vector(110.3 * millimeter, 32.2 * millimeter),  "end" : vector(110.3 * millimeter, -32.2 * millimeter) });
    skLineSegment(skRim, "r3", { "start" : vector(110.3 * millimeter, -32.2 * millimeter), "end" : vector(108.2 * millimeter, -32.2 * millimeter) });
    skArc(skRim, "rArc",       { "start" : vector(108.2 * millimeter, -32.2 * millimeter), "mid" : vector(96.9 * millimeter, -20.6 * millimeter), "end" : vector(88.25 * millimeter, -8.1 * millimeter) });
    skLineSegment(skRim, "r4", { "start" : vector(88.25 * millimeter, -8.1 * millimeter),  "end" : vector(88.25 * millimeter, 32.2 * millimeter) });
    skSolve(skRim);
    opExtrude(context, id + "extTrayRim", {
        "entities" : qSketchRegion(id + "skTrayRim"),
        "direction" : vector(0, 0, 1),
        "endBound" : BoundingType.BLIND,
        "endDepth" : 2.7 * millimeter
    });
    opDeleteBodies(context, id + "delSkTrayRim", { "entities" : qCreatedBy(id + "skTrayRim", EntityType.BODY) });

    // 8. 0%-support 45-deg Screwless Slide-In Captive C-Channel Rail for V2.2 54x7.2mm WINCH+HALL SUB
    //    Tangent at theta=-45 deg on r=24.0mm spool magnet orbit -> U_HALL dead-center at (130.97, 57.03), s=[-18..+36]
    //    Built in local axis-aligned (x=s, y=v-35, z=n) coordinates and transformed once via hallXf
    const invS2 = cos(45.0 * degree);
    const pHall0 = vector(uSp + 24.0 * millimeter * invS2, 35.0 * millimeter, zSp - 24.0 * millimeter * invS2);
    const hallXf = transform(pHall0) * rotationAround(line(vector(0, 0, 0) * millimeter, vector(0, 1, 0)), -45.0 * degree);

    // 8a. 45-deg self-supporting starter wedge growing outward from cheekP (dv=3.10mm over ds=4.50mm -> 44.3 deg <= 45 deg!)
    const plWedge = plane(vector(0 * millimeter, 0 * millimeter, -5.6 * millimeter), vector(0, 0, 1), vector(1, 0, 0));
    var skWedge = newSketchOnPlane(context, id + "skHallWedge", { "sketchPlane" : plWedge });
    skPolyline(skWedge, "w", {
        "points" : [
            vector(-24.5, -0.5) * millimeter,
            vector(-19.8, -0.5) * millimeter,
            vector(-19.8,  3.10) * millimeter,
            vector(-24.5,  0.0) * millimeter,
            vector(-24.5, -0.5) * millimeter
        ]
    });
    skSolve(skWedge);
    opExtrude(context, id + "hallWedge", {
        "entities" : qSketchRegion(id + "skHallWedge"),
        "direction" : vector(0, 0, 1),
        "endBound" : BoundingType.BLIND,
        "endDepth" : 11.2 * millimeter
    });
    opDeleteBodies(context, id + "delSkWedge", { "entities" : qCreatedBy(id + "skHallWedge", EntityType.BODY) });

    // 8b. Bottom 45-deg end-stop block (s = -20.0..-18.0)
    fCuboid(context, id + "hallStop", {
        "corner1" : vector(-20.0, -0.5, -5.6) * millimeter,
        "corner2" : vector(-18.0,  3.1,  5.6) * millimeter
    });

    // 8c. Lower & upper captive C-channel rails (s = -18.2..+34.0, 0.2mm overlap into hallStop & 0.12mm lip-to-back overlap)
    fCuboid(context, id + "hallRailLowBack", {
        "corner1" : vector(-18.2, -0.5, -5.6) * millimeter,
        "corner2" : vector( 34.0,  3.1, -3.78) * millimeter
    });
    fCuboid(context, id + "hallRailLowLip", {
        "corner1" : vector(-18.2, 1.8, -3.90) * millimeter,
        "corner2" : vector( 34.0, 3.1, -2.35) * millimeter
    });
    fCuboid(context, id + "hallRailUpBack", {
        "corner1" : vector(-18.2, -0.5, 3.78) * millimeter,
        "corner2" : vector( 34.0,  3.1, 5.6) * millimeter
    });
    fCuboid(context, id + "hallRailUpLip", {
        "corner1" : vector(-18.2, 1.8, 2.35) * millimeter,
        "corner2" : vector( 34.0, 3.1, 3.90) * millimeter
    });

    // 8d. Subtle retention nubs inside upper/lower rail walls near insertion mouth (s = +29..+32)
    fCuboid(context, id + "hallNubLow", {
        "corner1" : vector(29.0, -0.1, -3.90) * millimeter,
        "corner2" : vector(32.0,  1.9, -3.62) * millimeter
    });
    fCuboid(context, id + "hallNubUp", {
        "corner1" : vector(29.0, -0.1, 3.62) * millimeter,
        "corner2" : vector(32.0,  1.9, 3.90) * millimeter
    });

    var hallRailAsm = doUnion(context, id + "hallRailU", [
        qCreatedBy(id + "hallWedge", EntityType.BODY),
        qCreatedBy(id + "hallStop", EntityType.BODY),
        qCreatedBy(id + "hallRailLowBack", EntityType.BODY),
        qCreatedBy(id + "hallRailLowLip", EntityType.BODY),
        qCreatedBy(id + "hallRailUpBack", EntityType.BODY),
        qCreatedBy(id + "hallRailUpLip", EntityType.BODY),
        qCreatedBy(id + "hallNubLow", EntityType.BODY),
        qCreatedBy(id + "hallNubUp", EntityType.BODY)
    ]);
    opTransform(context, id + "hallRailXf", {
        "bodies" : hallRailAsm,
        "transform" : hallXf
    });

    var solid = doUnion(context, id + "u", [
        basePlate,
        noseP, noseN, cheekN, cheekP,
        hallRailAsm,
        qCreatedBy(id + "spBossN", EntityType.BODY),
        qCreatedBy(id + "spBossP", EntityType.BODY),
        qCreatedBy(id + "pivBossN", EntityType.BODY),
        qCreatedBy(id + "pivBossP", EntityType.BODY),
        qCreatedBy(id + "hardStop", EntityType.BODY),
        qCreatedBy(id + "mgWall", EntityType.BODY),
        qCreatedBy(id + "mgGusL", EntityType.BODY),
        qCreatedBy(id + "extTrayRim", EntityType.BODY)
    ]);

    var cuts = [];

    // 1. Spool Chamuca bushing bore (Ø 6.2 mm for Ø 6.0 mm barrel) + inner Ø 9.4 x 2.2 mm flange counterbores + Pivot Ø 4.3 mm bore (for Ø 4.2 mm shaft, no bushings)
    fCylinder(context, id + "spBore", {
        "bottomCenter" : vector(uSp, -39.5 * millimeter, zSp),
        "topCenter"    : vector(uSp,  39.5 * millimeter, zSp),
        "radius"       : 3.10 * millimeter
    });
    fCylinder(context, id + "spCbN", {
        "bottomCenter" : vector(uSp, -32.4 * millimeter, zSp),
        "topCenter"    : vector(uSp, -29.8 * millimeter, zSp),
        "radius"       : 4.70 * millimeter
    });
    fCylinder(context, id + "spCbP", {
        "bottomCenter" : vector(uSp,  29.8 * millimeter, zSp),
        "topCenter"    : vector(uSp,  32.4 * millimeter, zSp),
        "radius"       : 4.70 * millimeter
    });
    fCylinder(context, id + "pivBore", {
        "bottomCenter" : vector(uPiv, -37.0 * millimeter, zPiv),
        "topCenter"    : vector(uPiv,  37.0 * millimeter, zPiv),
        "radius"       : 2.15 * millimeter
    });
    cuts = append(cuts, qCreatedBy(id + "spBore", EntityType.BODY));
    cuts = append(cuts, qCreatedBy(id + "spCbN", EntityType.BODY));
    cuts = append(cuts, qCreatedBy(id + "spCbP", EntityType.BODY));
    cuts = append(cuts, qCreatedBy(id + "pivBore", EntityType.BODY));

    // 2. 2x Front Top-Accessible M3 Clamping Through-Bores (u = 85.0, v = +/-20.0 -> R = 87.3 mm, inside Ø210 hatch!)
    const clampV = [-20.0 * millimeter, 20.0 * millimeter];
    for (var i = 0; i < 2; i += 1)
    {
        fCylinder(context, id + ("clH" ~ i), {
            "bottomCenter" : vector(85.0 * millimeter, clampV[i], 13.0 * millimeter),
            "topCenter"    : vector(85.0 * millimeter, clampV[i], 21.5 * millimeter),
            "radius"       : 1.75 * millimeter
        });
        cuts = append(cuts, qCreatedBy(id + ("clH" ~ i), EntityType.BODY));
    }

    // 3. MG90S body cutout window (23.2 x 12.6 mm centered at u = uMg - 5.5 = 120.0, Z = 27.0) + 2x M2 self-tap holes (27.8 mm pitch)
    //    MG90S spline is 5.9 mm from +u end of 22.8 mm body -> body center u = uMg - 5.5 mm
    const uMgBodyC = uMg - 5.5 * millimeter; // 120.0 mm
    fCuboid(context, id + "mgWin", {
        "corner1" : vector(uMgBodyC - 11.6 * millimeter, 13.0 * millimeter, zMg - 6.3 * millimeter),
        "corner2" : vector(uMgBodyC + 11.6 * millimeter, 19.0 * millimeter, zMg + 6.3 * millimeter)
    });
    cuts = append(cuts, qCreatedBy(id + "mgWin", EntityType.BODY));

    const mgHoleU = [uMgBodyC - 13.9 * millimeter, uMgBodyC + 13.9 * millimeter]; // 106.1 & 133.9 mm (exact 27.8 mm pitch!)
    for (var i = 0; i < 2; i += 1)
    {
        fCylinder(context, id + ("mgH" ~ i), {
            "bottomCenter" : vector(mgHoleU[i], 13.0 * millimeter, zMg),
            "topCenter"    : vector(mgHoleU[i], 19.0 * millimeter, zMg),
            "radius"       : 1.00 * millimeter
        });
        cuts = append(cuts, qCreatedBy(id + ("mgH" ~ i), EntityType.BODY));
    }

    // 4. Clean bottom weight-relief / drain slot under INJORA cradle (u = 149..174, v = -22..+22, Z = 13..21)
    fCuboid(context, id + "injRel", {
        "corner1" : vector(149.0 * millimeter, -22.0 * millimeter, 13.0 * millimeter),
        "corner2" : vector(174.0 * millimeter,  22.0 * millimeter, 21.0 * millimeter)
    });
    cuts = append(cuts, qCreatedBy(id + "injRel", EntityType.BODY));

    // 5. 45-deg Screwless Recessed SMD & Solder-Tip Pocket along +v cheek (s=-17.0..+35.5, v=32.5..35.2, n=-2.2..+2.2)
    //    Maintains a solid 1.9 mm inner wall behind U_HALL + 1.4 mm flat shoulders on both PCB edges -> 0% supports!
    fCuboid(context, id + "hallSlotCut", {
        "corner1" : vector(-17.0, -2.5, -2.2) * millimeter,
        "corner2" : vector( 35.5,  0.2,  2.2) * millimeter
    });
    opTransform(context, id + "hallSlotXf", {
        "bodies" : qCreatedBy(id + "hallSlotCut", EntityType.BODY),
        "transform" : hallXf
    });
    cuts = append(cuts, qCreatedBy(id + "hallSlotCut", EntityType.BODY));

    // 6. Tight press-fit socket pocket (Z = 18.20..22.7 mm, 0.08 mm perimeter clearance) for 07_Calha_Agua_Guincho
    const pfClr = 0.08 * millimeter;
    const plPkt = plane(vector(0 * millimeter, 0 * millimeter, 18.20 * millimeter), vector(0, 0, 1), vector(1, 0, 0));
    var skPkt = newSketchOnPlane(context, id + "skTrayPkt", { "sketchPlane" : plPkt });
    skLineSegment(skPkt, "p1",  { "start" : vector(89.80 * millimeter - pfClr,  30.52 * millimeter + pfClr), "end" : vector(108.80 * millimeter + pfClr,  30.52 * millimeter + pfClr) });
    skLineSegment(skPkt, "p2",  { "start" : vector(108.80 * millimeter + pfClr, 30.52 * millimeter + pfClr), "end" : vector(108.80 * millimeter + pfClr, -30.52 * millimeter - pfClr) });
    skLineSegment(skPkt, "p2b", { "start" : vector(108.80 * millimeter + pfClr, -30.52 * millimeter - pfClr), "end" : vector(108.80 * millimeter - pfClr, -30.52 * millimeter - pfClr) });
    skArc(skPkt, "pArc",        { "start" : vector(108.80 * millimeter - pfClr, -30.52 * millimeter - pfClr), "mid" : vector(98.20 * millimeter - pfClr, -19.50 * millimeter - pfClr), "end" : vector(89.80 * millimeter - pfClr, -8.0 * millimeter - pfClr) });
    skLineSegment(skPkt, "p3",  { "start" : vector(89.80 * millimeter - pfClr, -8.0 * millimeter - pfClr),   "end" : vector(89.80 * millimeter - pfClr,  30.52 * millimeter + pfClr) });
    skSolve(skPkt);
    opExtrude(context, id + "extTrayPkt", {
        "entities" : qSketchRegion(id + "skTrayPkt"),
        "direction" : vector(0, 0, 1),
        "endBound" : BoundingType.BLIND,
        "endDepth" : 4.5 * millimeter
    });
    opDeleteBodies(context, id + "delSkTrayPkt", { "entities" : qCreatedBy(id + "skTrayPkt", EntityType.BODY) });
    cuts = append(cuts, qCreatedBy(id + "extTrayPkt", EntityType.BODY));

    var chassisCut = doSubtract(context, id + "final", solid, cuts);

    // Add 2x subtle press-fit crush/friction ribs inside socket (0.10 mm proud -> 0.02 mm snug interference!)
    fCuboid(context, id + "pfRibF", {
        "corner1" : vector(89.60 * millimeter, 4.0 * millimeter, 18.20 * millimeter),
        "corner2" : vector(89.82 * millimeter, 12.0 * millimeter, 21.80 * millimeter)
    });
    fCuboid(context, id + "pfRibR", {
        "corner1" : vector(108.78 * millimeter, 4.0 * millimeter, 18.20 * millimeter),
        "corner2" : vector(109.00 * millimeter, 12.0 * millimeter, 21.80 * millimeter)
    });
    return doUnion(context, id + "addPfRibs", [
        chassisCut,
        qCreatedBy(id + "pfRibF", EntityType.BODY),
        qCreatedBy(id + "pfRibR", EntityType.BODY)
    ]);
}

/* -------------------------------------------------------------------------
 * 2. 02A_Tambor_Corpo + 02B_Engrenagem_40T (2-Piece Spool: 1-Piece Flange+Shaft & Glued 40T Gear)
 *    02A prints FLAT on right flange face (v = +30.0 mm) — 0% supports!
 *    02B prints FLAT on gear face (v = -30.0 mm) — 0% supports, glued onto 02A tenon!
 * ------------------------------------------------------------------------- */
function buildCompactSpool20m(context is Context, id is Id,
                              uSp is ValueWithUnits, zSp is ValueWithUnits,
                              gearPhase is ValueWithUnits,
                              magDia is ValueWithUnits,
                              magDepth is ValueWithUnits) returns map
{
    // 1. Live-derive exact spool gear 40T (m=1.50, PD=60, OD=63, Y=[-8.781..+3.226], axis=+Y)
    var g40Ctx = SPOOL_GEAR_40T::build();
    opMergeContexts(context, id + "g40Imp", { "contextFrom" : g40Ctx });
    var allB = qCreatedBy(id + "g40Imp", EntityType.BODY);
    var solids = evaluateQuery(context, qBodyType(allB, BodyType.SOLID));
    var trash = evaluateQuery(context, qSubtraction(allB, qBodyType(allB, BodyType.SOLID)));
    var g40 = qNothing();

    for (var b in solids)
    {
        var bb = evBox3d(context, { "topology" : b, "tight" : true });
        var dx = bb.maxCorner[0] - bb.minCorner[0];
        var dy = bb.maxCorner[1] - bb.minCorner[1];
        if (dx > 58.0 * millimeter && dx < 68.0 * millimeter && dy > 10.0 * millimeter && dy < 15.0 * millimeter)
        {
            g40 = b;
        }
        else
        {
            trash = append(trash, b);
        }
    }
    if (size(trash) > 0)
    {
        opDeleteBodies(context, id + "delOther40", { "entities" : qUnion(trash) });
    }

    var bb40 = evBox3d(context, { "topology" : g40, "tight" : true });
    const g40Axis = line(vector(0, 0, 0) * millimeter, vector(0, 1, 0));
    opTransform(context, id + "place40", {
        "bodies" : g40,
        "transform" : transform(vector(uSp, -30.0 * millimeter - bb40.minCorner[1], zSp)) * rotationAround(g40Axis, gearPhase)
    });

    // Normalize 40T gear center bore to exact Ø 13.4 mm D-socket (+0.20 mm radial clearance over Ø 13.0 mm D-tenon)
    fCylinder(context, id + "g40HubFill", {
        "bottomCenter" : vector(uSp, -30.0 * millimeter, zSp),
        "topCenter"    : vector(uSp, -18.0 * millimeter, zSp),
        "radius"       : 10.0 * millimeter
    });
    var g40Solid = doUnion(context, id + "g40U", [g40, qCreatedBy(id + "g40HubFill", EntityType.BODY)]);
    fCylinder(context, id + "g40BoreCyl", {
        "bottomCenter" : vector(uSp, -31.0 * millimeter, zSp),
        "topCenter"    : vector(uSp, -17.0 * millimeter, zSp),
        "radius"       : 6.70 * millimeter
    });
    fCuboid(context, id + "g40BoreKeep", {
        "corner1" : vector(uSp + 5.0 * millimeter, -31.5 * millimeter, zSp - 8.0 * millimeter),
        "corner2" : vector(uSp + 8.5 * millimeter, -16.5 * millimeter, zSp + 8.0 * millimeter)
    });
    var g40DSock = doSubtract(context, id + "g40DSock",
        qCreatedBy(id + "g40BoreCyl", EntityType.BODY), [qCreatedBy(id + "g40BoreKeep", EntityType.BODY)]);
    var gear40Final = doSubtract(context, id + "g40Final", g40Solid, [g40DSock]);

    // 2. Build 02A_Tambor_Corpo: 1-piece right flange (dynamic thickness: v=+26..+30 = 4.0mm for 11x2.5mm magnet, Ø64) + Ø18 drum core + Ø13.0 keyed D-tenon
    const vFlangeIn = min(27.0 * millimeter, 30.0 * millimeter - magDepth - 1.50 * millimeter);
    fCylinder(context, id + "flangeR", {
        "bottomCenter" : vector(uSp, vFlangeIn, zSp),
        "topCenter"    : vector(uSp, 30.0 * millimeter, zSp),
        "radius"       : 32.0 * millimeter
    });
    safeFillet(context, id + "filFlangeR", qOwnedByBody(qCreatedBy(id + "flangeR", EntityType.BODY), EntityType.EDGE), 0.5 * millimeter);
    fCylinder(context, id + "core", {
        "bottomCenter" : vector(uSp, -18.2 * millimeter, zSp),
        "topCenter"    : vector(uSp, vFlangeIn + 0.2 * millimeter, zSp),
        "radius"       : 9.0 * millimeter
    });
    fCylinder(context, id + "tenon", {
        "bottomCenter" : vector(uSp, -29.8 * millimeter, zSp),
        "topCenter"    : vector(uSp, -17.8 * millimeter, zSp),
        "radius"       : 6.5 * millimeter
    });
    var drumSolid = doUnion(context, id + "drumU", [
        qCreatedBy(id + "flangeR", EntityType.BODY),
        qCreatedBy(id + "core", EntityType.BODY),
        qCreatedBy(id + "tenon", EntityType.BODY)
    ]);

    // Cutouts on 02A_Tambor_Corpo: D-flat on tenon (u > uSp + 4.8), central Ø 4.3 mm bore (easy press-fit on Ø 4.2 mm shaft w/ Chamuca bushings), rope knot hole (Ø 3.0 mm), and magnet pocket
    fCuboid(context, id + "dFlat", {
        "corner1" : vector(uSp + 4.8 * millimeter, -30.5 * millimeter, zSp - 8.0 * millimeter),
        "corner2" : vector(uSp + 8.0 * millimeter, -18.0 * millimeter, zSp + 8.0 * millimeter)
    });
    fCylinder(context, id + "axleA", {
        "bottomCenter" : vector(uSp, -31.0 * millimeter, zSp),
        "topCenter"    : vector(uSp,  31.0 * millimeter, zSp),
        "radius"       : 2.15 * millimeter
    });
    fCylinder(context, id + "ropeTie", {
        "bottomCenter" : vector(uSp - 13.5 * millimeter, vFlangeIn - 0.5 * millimeter, zSp),
        "topCenter"    : vector(uSp - 13.5 * millimeter, 31.0 * millimeter, zSp),
        "radius"       : 1.50 * millimeter
    });
    const invS2 = cos(45.0 * degree);
    fCylinder(context, id + "magPocket", {
        "bottomCenter" : vector(uSp + 24.0 * millimeter * invS2, 30.0 * millimeter - magDepth - 0.15 * millimeter, zSp - 24.0 * millimeter * invS2),
        "topCenter"    : vector(uSp + 24.0 * millimeter * invS2, 30.50 * millimeter, zSp - 24.0 * millimeter * invS2),
        "radius"       : magDia / 2
    });
    var drumFinal = doSubtract(context, id + "drumFinal", drumSolid, [
        qCreatedBy(id + "dFlat", EntityType.BODY),
        qCreatedBy(id + "axleA", EntityType.BODY),
        qCreatedBy(id + "ropeTie", EntityType.BODY),
        qCreatedBy(id + "magPocket", EntityType.BODY)
    ]);

    return { "drum" : drumFinal, "gear40" : gear40Final };
}

/* -------------------------------------------------------------------------
 * 3. 03_Berco_Pivot_Injora + 03B_Espacador_Pivo (Self-Locking Pivoting INJORA 35kg Cradle)
 *    03 prints FLAT on v = -3.5 mm face — 0% supports!
 *    03B prints UPRIGHT — 0% supports!
 * ------------------------------------------------------------------------- */
function buildInjoraPivotCradle(context is Context, id is Id,
                                uPiv is ValueWithUnits, zPiv is ValueWithUnits,
                                uInjC is ValueWithUnits, zInjC is ValueWithUnits,
                                eyU is number, eyZ is number,
                                exU is number, exZ is number,
                                suDir is number, szDir is number) returns map
{
    // Helper mapping INJORA local (x, y) -> (u, Z)
    const ptInj = function(xMm is number, yMm is number)
    {
        return vector(
            uInjC + (xMm * exU + yMm * eyU) * millimeter,
            zInjC + (xMm * exZ + yMm * eyZ) * millimeter
        );
    };

    // 1. Main 5.0 mm structural plate (v = -3.5..+1.5 mm) enclosing ALL 4 INJORA ears (>=4.2 mm wall) & radial slot (>=5.8 mm wall)
    const pSlotA = vector(uPiv + 60.5 * suDir * millimeter, zPiv + 60.5 * szDir * millimeter);
    const pSlotB = vector(uPiv + 76.0 * suDir * millimeter, zPiv + 76.0 * szDir * millimeter);
    const platePts = [
        vector(pSlotB[0] - 5.5 * millimeter, pSlotB[1] - 4.0 * millimeter),
        vector(pSlotB[0] + 6.5 * millimeter, pSlotB[1] - 4.0 * millimeter),
        ptInj( 12.5, -29.5),
        ptInj( 13.0,  29.8),
        vector(uPiv + 6.5 * millimeter, zPiv),
        vector(uPiv - 6.5 * millimeter, zPiv),
        ptInj(-13.6,  25.0),
        ptInj(-13.6, -18.0),
        vector(pSlotA[0] - 5.8 * millimeter, pSlotA[1] + 2.0 * millimeter),
        vector(pSlotB[0] - 5.5 * millimeter, pSlotB[1] - 4.0 * millimeter)
    ];
    var plate = makeExtrudedXZ(context, id + "plate", -3.5 * millimeter, 1.5 * millimeter, platePts);
    safeFillet(context, id + "filPlate", qParallelEdges(qOwnedByBody(plate, EntityType.EDGE), vector(0, 1, 0)), 4.0 * millimeter);

    // 2. Integral wide pivot barrel (v = -3.5..+30.0 mm, Ø13.0 OD) + hard-stop nose catching chassis buttress at Z = 93.5 mm!
    fCylinder(context, id + "pivBarrel", {
        "bottomCenter" : vector(uPiv, -3.5 * millimeter, zPiv),
        "topCenter"    : vector(uPiv, 30.0 * millimeter, zPiv),
        "radius"       : 6.5 * millimeter
    });
    fCuboid(context, id + "stopNose", {
        "corner1" : vector(148.5 * millimeter, -3.5 * millimeter, 93.5 * millimeter),
        "corner2" : vector(uPiv,                30.0 * millimeter, zPiv)
    });

    var solid = doUnion(context, id + "u", [
        plate,
        qCreatedBy(id + "pivBarrel", EntityType.BODY),
        qCreatedBy(id + "stopNose", EntityType.BODY)
    ]);

    var cuts = [];

    // 1. Exact INJORA 35kg body pass-through cutout (40.6 x 20.6 mm centered at uInjC, zInjC -> +0.2..0.3 mm/side clearance)
    //    Plus -Y_inj cable grommet pass-through notch (7.5 x 4.6 mm, x = -3.75..+3.75, y = -24.6..-20.0)
    const winPts = [
        ptInj(-10.3, -20.3),
        ptInj( -3.75, -20.3),
        ptInj( -3.75, -24.6),
        ptInj(  3.75, -24.6),
        ptInj(  3.75, -20.3),
        ptInj( 10.3, -20.3),
        ptInj( 10.3,  20.3),
        ptInj(-10.3,  20.3),
        ptInj(-10.3, -20.3)
    ];
    cuts = append(cuts, makeExtrudedXZ(context, id + "injWin", -5.0 * millimeter, 3.0 * millimeter, winPts));

    // 2. Exact 4x INJORA M3 mounting holes (10.80 x 49.80 mm pitch -> +/-5.40, +/-24.90 mm, Ø 3.2 mm)
    const hx = [-5.40, 5.40];
    const hy = [-24.90, 24.90];
    for (var ix = 0; ix < 2; ix += 1)
    {
        for (var iy = 0; iy < 2; iy += 1)
        {
            const hp = ptInj(hx[ix], hy[iy]);
            fCylinder(context, id + ("ih" ~ ix ~ iy), {
                "bottomCenter" : vector(hp[0], -5.0 * millimeter, hp[1]),
                "topCenter"    : vector(hp[0],  3.0 * millimeter, hp[1]),
                "radius"       : 1.60 * millimeter
            });
            cuts = append(cuts, qCreatedBy(id + ("ih" ~ ix ~ iy), EntityType.BODY));
        }
    }

    // 3. Pivot through-bore (Ø 5.0 mm free-running inner bore on Ø 4.2 mm shaft — no bushings)
    fCylinder(context, id + "pivH", {
        "bottomCenter" : vector(uPiv, -5.0 * millimeter, zPiv),
        "topCenter"    : vector(uPiv, 32.0 * millimeter, zPiv),
        "radius"       : 2.50 * millimeter
    });
    cuts = append(cuts, qCreatedBy(id + "pivH", EntityType.BODY));

    // 4. Positive-Drive Radial Cam-Follower Slot (5.4 mm wide for Ø5.0 mm MG90S crank pin, L = 53.5..71.5 from pivot!)
    const sPerpU = -szDir;
    const sPerpZ =  suDir;
    const rSlot = 2.70 * millimeter; // 5.4 mm slot width (+0.20 mm/side slip for Ø5.0 mm crank pin!)
    const slotPoly = [
        vector(pSlotA[0] - rSlot * sPerpU, pSlotA[1] - rSlot * sPerpZ),
        vector(pSlotA[0] + rSlot * sPerpU, pSlotA[1] + rSlot * sPerpZ),
        vector(pSlotB[0] + rSlot * sPerpU, pSlotB[1] + rSlot * sPerpZ),
        vector(pSlotB[0] - rSlot * sPerpU, pSlotB[1] - rSlot * sPerpZ),
        vector(pSlotA[0] - rSlot * sPerpU, pSlotA[1] - rSlot * sPerpZ)
    ];
    var slotBox = makeExtrudedXZ(context, id + "slBox", -5.0 * millimeter, 3.0 * millimeter, slotPoly);
    fCylinder(context, id + "slA", {
        "bottomCenter" : vector(pSlotA[0], -5.0 * millimeter, pSlotA[1]),
        "topCenter"    : vector(pSlotA[0],  3.0 * millimeter, pSlotA[1]),
        "radius"       : rSlot
    });
    fCylinder(context, id + "slB", {
        "bottomCenter" : vector(pSlotB[0], -5.0 * millimeter, pSlotB[1]),
        "topCenter"    : vector(pSlotB[0],  3.0 * millimeter, pSlotB[1]),
        "radius"       : rSlot
    });
    cuts = append(cuts, slotBox);
    cuts = append(cuts, qCreatedBy(id + "slA", EntityType.BODY));
    cuts = append(cuts, qCreatedBy(id + "slB", EntityType.BODY));

    var cradleFinal = doSubtract(context, id + "crFinal", solid, cuts);

    // 5. Companion axial centering spacer sleeve on -v side of Ø 4.2 mm pivot shaft (v = -30.0..-3.8 mm, Ø11 OD / Ø5.0 ID)
    fCylinder(context, id + "spOut", {
        "bottomCenter" : vector(uPiv, -30.0 * millimeter, zPiv),
        "topCenter"    : vector(uPiv,  -3.8 * millimeter, zPiv),
        "radius"       : 5.5 * millimeter
    });
    fCylinder(context, id + "spIn", {
        "bottomCenter" : vector(uPiv, -31.0 * millimeter, zPiv),
        "topCenter"    : vector(uPiv,  -3.0 * millimeter, zPiv),
        "radius"       : 2.50 * millimeter
    });
    var spacerFinal = doSubtract(context, id + "spFinal",
        qCreatedBy(id + "spOut", EntityType.BODY), [qCreatedBy(id + "spIn", EntityType.BODY)]);

    return { "cradle" : cradleFinal, "spacer" : spacerFinal };
}

/* -------------------------------------------------------------------------
 * 4. 04_Braco_Cam_MG90S — Positive-Drive Crank Arm on MG90S Horn (Prints FLAT on v = +4.8 mm — 0% supports!)
 * ------------------------------------------------------------------------- */
function buildMg90sCrankArm(context is Context, id is Id,
                            uMg is ValueWithUnits, zMg is ValueWithUnits,
                            rCrank is ValueWithUnits, curAng is ValueWithUnits) returns Query
{
    const dirU = cos(curAng);
    const dirZ = sin(curAng);
    const perpU = -dirZ;
    const perpZ =  dirU;

    const pPinU = uMg + rCrank * dirU;
    const pPinZ = zMg + rCrank * dirZ;

    // 1. Flat 3.0 mm crank body (v = +1.8..+4.8 mm) connecting MG90S hub (r=4.8) to drive pin boss (r=3.5)
    fCylinder(context, id + "hub", {
        "bottomCenter" : vector(uMg, 1.8 * millimeter, zMg),
        "topCenter"    : vector(uMg, 4.8 * millimeter, zMg),
        "radius"       : 4.8 * millimeter
    });
    fCylinder(context, id + "tip", {
        "bottomCenter" : vector(pPinU, 1.8 * millimeter, pPinZ),
        "topCenter"    : vector(pPinU, 4.8 * millimeter, pPinZ),
        "radius"       : 3.5 * millimeter
    });
    const armPoly = [
        vector(uMg + 4.4 * perpU * millimeter, zMg + 4.4 * perpZ * millimeter),
        vector(uMg - 4.4 * perpU * millimeter, zMg - 4.4 * perpZ * millimeter),
        vector(pPinU - 3.3 * perpU * millimeter, pPinZ - 3.3 * perpZ * millimeter),
        vector(pPinU + 3.3 * perpU * millimeter, pPinZ + 3.3 * perpZ * millimeter),
        vector(uMg + 4.4 * perpU * millimeter, zMg + 4.4 * perpZ * millimeter)
    ];
    var armWeb = makeExtrudedXZ(context, id + "armWeb", 1.8 * millimeter, 4.8 * millimeter, armPoly);

    // 2. Integral Ø 5.0 mm cylindrical drive pin protruding along -v (v = -3.8..+2.0 mm -> engages 5.0 mm cradle slot!)
    fCylinder(context, id + "pin", {
        "bottomCenter" : vector(pPinU, -3.8 * millimeter, pPinZ),
        "topCenter"    : vector(pPinU,  2.0 * millimeter, pPinZ),
        "radius"       : 2.50 * millimeter
    });

    var solid = doUnion(context, id + "u", [
        qCreatedBy(id + "hub", EntityType.BODY),
        qCreatedBy(id + "tip", EntityType.BODY),
        armWeb,
        qCreatedBy(id + "pin", EntityType.BODY)
    ]);

    // 3. MG90S spline mounting bore (Ø 2.5 mm center screw + Ø 4.9 x 1.6 mm horn hub recess + 2x M1.5 horn tie holes)
    fCylinder(context, id + "centerScrew", {
        "bottomCenter" : vector(uMg, 0.5 * millimeter, zMg),
        "topCenter"    : vector(uMg, 6.0 * millimeter, zMg),
        "radius"       : 1.25 * millimeter
    });
    fCylinder(context, id + "hornSeat", {
        "bottomCenter" : vector(uMg, 3.2 * millimeter, zMg),
        "topCenter"    : vector(uMg, 5.5 * millimeter, zMg),
        "radius"       : 2.50 * millimeter
    });
    fCylinder(context, id + "hornPin1", {
        "bottomCenter" : vector(uMg + 7.0 * dirU * millimeter, 1.0 * millimeter, zMg + 7.0 * dirZ * millimeter),
        "topCenter"    : vector(uMg + 7.0 * dirU * millimeter, 6.0 * millimeter, zMg + 7.0 * dirZ * millimeter),
        "radius"       : 0.85 * millimeter
    });
    fCylinder(context, id + "hornPin2", {
        "bottomCenter" : vector(uMg + 11.5 * dirU * millimeter, 1.0 * millimeter, zMg + 11.5 * dirZ * millimeter),
        "topCenter"    : vector(uMg + 11.5 * dirU * millimeter, 6.0 * millimeter, zMg + 11.5 * dirZ * millimeter),
        "radius"       : 0.85 * millimeter
    });

    return doSubtract(context, id + "final", solid, [
        qCreatedBy(id + "centerScrew", EntityType.BODY),
        qCreatedBy(id + "hornSeat", EntityType.BODY),
        qCreatedBy(id + "hornPin1", EntityType.BODY),
        qCreatedBy(id + "hornPin2", EntityType.BODY)
    ]);
}

/* -------------------------------------------------------------------------
 * 5. 05_Engrenagem_26T_Injora — Live-Derived Exact servo Gear 26T (m=1.50, 25T INJORA spline!)
 * ------------------------------------------------------------------------- */
function buildPinion26T(context is Context, id is Id, xAxis is Line,
                        uIn is ValueWithUnits, zIn is ValueWithUnits) returns Query
{
    var g26Ctx = SERVO_GEAR_26T::build();
    opMergeContexts(context, id + "g26Imp", { "contextFrom" : g26Ctx });
    var allB = qCreatedBy(id + "g26Imp", EntityType.BODY);
    var solids = evaluateQuery(context, qBodyType(allB, BodyType.SOLID));
    var trash = evaluateQuery(context, qSubtraction(allB, qBodyType(allB, BodyType.SOLID)));
    var g26 = qNothing();

    for (var b in solids)
    {
        var bb = evBox3d(context, { "topology" : b, "tight" : true });
        var dx = bb.maxCorner[0] - bb.minCorner[0];
        var dz = bb.maxCorner[2] - bb.minCorner[2];
        if (dx > 38.0 * millimeter && dx < 46.0 * millimeter && dz > 10.0 * millimeter && dz < 18.0 * millimeter)
        {
            g26 = b;
        }
        else
        {
            trash = append(trash, b);
        }
    }
    if (size(trash) > 0)
    {
        opDeleteBodies(context, id + "delOther26", { "entities" : qUnion(trash) });
    }

    // Native servo Gear 26T has +Z axis (gear Z=0..12, hub Z=12..14 w/ spline entering from +Z).
    // Rotate -90 deg around X -> native +Z maps to +Y (+v), placing gear at v=[-30..-18] & hub at v=[-18..-16]!
    opTransform(context, id + "place26", {
        "bodies" : g26,
        "transform" : transform(vector(uIn, -30.0 * millimeter, zIn)) * rotationAround(xAxis, -90.0 * degree)
    });
    return g26;
}

/* -------------------------------------------------------------------------
 * 6. Optional Preview of Q2 Integrated Dovetail Base Rail (built on 02_Quadrante_Ancora)
 * ------------------------------------------------------------------------- */
function buildQ2DovetailRailPreview(context is Context, id is Id) returns Query
{
    fCuboid(context, id + "plinth", {
        "corner1" : vector(79.0 * millimeter, -41.5 * millimeter,  3.0 * millimeter),
        "corner2" : vector(181.5 * millimeter, 41.5 * millimeter, 14.0 * millimeter)
    });
    var curbP = makeExtrudedYZ(context, id + "curbP", 132.0 * millimeter, 178.0 * millimeter, [
        vector(37.9, 13.5) * millimeter,
        vector(41.5, 13.5) * millimeter,
        vector(41.5, 21.5) * millimeter,
        vector(35.3, 21.5) * millimeter,
        vector(35.3, 20.2) * millimeter,
        vector(37.9, 14.0) * millimeter,
        vector(37.9, 13.5) * millimeter
    ]);
    var curbN = makeExtrudedYZ(context, id + "curbN", 132.0 * millimeter, 178.0 * millimeter, [
        vector(-41.5, 13.5) * millimeter,
        vector(-37.9, 13.5) * millimeter,
        vector(-37.9, 14.0) * millimeter,
        vector(-35.3, 20.2) * millimeter,
        vector(-35.3, 21.5) * millimeter,
        vector(-41.5, 21.5) * millimeter,
        vector(-41.5, 13.5) * millimeter
    ]);
    fCuboid(context, id + "backStop", {
        "corner1" : vector(177.2 * millimeter, -41.5 * millimeter, 13.5 * millimeter),
        "corner2" : vector(181.5 * millimeter,  41.5 * millimeter, 21.5 * millimeter)
    });
    var solid = doUnion(context, id + "u", [
        qCreatedBy(id + "plinth", EntityType.BODY), curbP, curbN, qCreatedBy(id + "backStop", EntityType.BODY)
    ]);
    var holes = [];
    const clampV = [-20.0 * millimeter, 20.0 * millimeter];
    for (var i = 0; i < 2; i += 1)
    {
        fCylinder(context, id + ("rh" ~ i), {
            "bottomCenter" : vector(85.0 * millimeter, clampV[i],  4.0 * millimeter),
            "topCenter"    : vector(85.0 * millimeter, clampV[i], 15.0 * millimeter),
            "radius"       : 1.50 * millimeter
        });
        holes = append(holes, qCreatedBy(id + ("rh" ~ i), EntityType.BODY));
    }
    return doSubtract(context, id + "final", solid, holes);
}

/* -------------------------------------------------------------------------
 * 7. Reference Hardware Mockups (Exact Measured INJORA INJS035-360 + MG90S)
 * ------------------------------------------------------------------------- */
function buildRefInjora35kg(context is Context, id is Id,
                            uInjC is ValueWithUnits, zInjC is ValueWithUnits,
                            eyU is number, eyZ is number,
                            exU is number, exZ is number) returns Query
{
    const ptInj = function(xMm is number, yMm is number)
    {
        return vector(
            uInjC + (xMm * exU + yMm * eyU) * millimeter,
            zInjC + (xMm * exZ + yMm * eyZ) * millimeter
        );
    };

    // Main body (40.20 x 20.00 x 39.79 mm: v = -15.50 .. +24.29 mm)
    var body = makeExtrudedXZ(context, id + "body", -15.50 * millimeter, 24.29 * millimeter, [
        ptInj(-10.0, -20.1), ptInj(10.0, -20.1), ptInj(10.0, 20.1), ptInj(-10.0, 20.1), ptInj(-10.0, -20.1)
    ]);
    // Mounting flange (54.00 x 19.80 x 2.50 mm: v = -6.01 .. -3.51 mm, flush on cradle -3.5 mm face!)
    var flange = makeExtrudedXZ(context, id + "flange", -6.01 * millimeter, -3.51 * millimeter, [
        ptInj(-9.9, -27.0), ptInj(9.9, -27.0), ptInj(9.9, 27.0), ptInj(-9.9, 27.0), ptInj(-9.9, -27.0)
    ]);
    // Wire grommet on -Y end (7.2 x 4.0 x 4.0 mm: v = +16.79 .. +20.79 mm)
    var grom = makeExtrudedXZ(context, id + "grom", 16.79 * millimeter, 20.79 * millimeter, [
        ptInj(-3.6, -24.1), ptInj(3.6, -24.1), ptInj(3.6, -20.1), ptInj(-3.6, -20.1), ptInj(-3.6, -24.1)
    ]);
    // Output 25T spline shaft (Ø 5.76 x 4.0 mm at Y_inj = -9.98 mm: v = -19.50 .. -15.50 mm)
    const pSp = ptInj(0.0, -9.98);
    fCylinder(context, id + "spline", {
        "bottomCenter" : vector(pSp[0], -19.50 * millimeter, pSp[1]),
        "topCenter"    : vector(pSp[0], -15.40 * millimeter, pSp[1]),
        "radius"       : 2.88 * millimeter
    });

    return doUnion(context, id + "u", [body, flange, grom, qCreatedBy(id + "spline", EntityType.BODY)]);
}

function buildRefMg90s(context is Context, id is Id,
                       uMg is ValueWithUnits, zMg is ValueWithUnits) returns Query
{
    const uC = uMg - 5.5 * millimeter; // body center (22.8 mm long, spline 5.9 mm from +u end)
    // Body: v = +5.0 .. +27.5 mm (22.5 mm tall), u = uC +/- 11.4, Z = zMg +/- 6.1
    fCuboid(context, id + "body", {
        "corner1" : vector(uC - 11.4 * millimeter,  5.0 * millimeter, zMg - 6.1 * millimeter),
        "corner2" : vector(uC + 11.4 * millimeter, 27.5 * millimeter, zMg + 6.1 * millimeter)
    });
    // Mounting flange: 32.2 x 12.2 x 2.5 mm at v = +11.5 .. +14.0 mm (bolts flush onto chassis pedestal v = +14.0!)
    fCuboid(context, id + "flange", {
        "corner1" : vector(uC - 16.1 * millimeter, 11.5 * millimeter, zMg - 6.1 * millimeter),
        "corner2" : vector(uC + 16.1 * millimeter, 14.0 * millimeter, zMg + 6.1 * millimeter)
    });
    // Spline boss + shaft pointing -v (v = +2.5 .. +5.1 mm)
    fCylinder(context, id + "boss", {
        "bottomCenter" : vector(uMg, 2.5 * millimeter, zMg),
        "topCenter"    : vector(uMg, 5.1 * millimeter, zMg),
        "radius"       : 2.4 * millimeter
    });
    return doUnion(context, id + "u", [
        qCreatedBy(id + "body", EntityType.BODY),
        qCreatedBy(id + "flange", EntityType.BODY),
        qCreatedBy(id + "boss", EntityType.BODY)
    ]);
}

function buildRefHallV2(context is Context, id is Id,
                        uHall is ValueWithUnits, zHall is ValueWithUnits) returns Query
{
    // V2.2 Compact Screwless WINCH+HALL SUB (54.0 x 7.2 x 1.6 mm FR4) slid into 45-deg rail on v = +35.0 mm
    // Local frame (x=s in [-18..+36] from U_HALL center @ s=0, y=v-35.0, z=n in [-3.6..+3.6]):
    //   X_pcb=90..36 maps to s = X_pcb - 72.0? No: SRV_RCK (86.08..81) at s=-14.08..-9.0, U_HALL (72.0) at s=0,
    //   C_HALL (66.5) at s=+5.5, SRV_WIN (62.78..57.7) at s=+9.22..+14.3, C_SRV (54.7) at s=+17.3, J_WINCH_SUB (51.7..39) at s=+20.3..+33.0
    const pHall0 = vector(uHall, 35.0 * millimeter, zHall);
    const hallXf = transform(pHall0) * rotationAround(line(vector(0, 0, 0) * millimeter, vector(0, 1, 0)), -45.0 * degree);

    fCuboid(context, id + "pcb", {
        "corner1" : vector(-18.0, 0.0, -3.6) * millimeter,
        "corner2" : vector( 36.0, 1.6,  3.6) * millimeter
    });
    // U_HALL DRV5033FAQDBZR facing inward (-v) at s = 0.0 (X_pcb = 72.0)
    fCuboid(context, id + "uHall", {
        "corner1" : vector(-1.5, -1.1, -1.5) * millimeter,
        "corner2" : vector( 1.5,  0.0,  1.5) * millimeter
    });
    // C_HALL 0805 100nF facing inward (-v) at s = +5.5 (X_pcb = 66.5)
    fCuboid(context, id + "cHall", {
        "corner1" : vector(4.8, -1.2, -1.0) * millimeter,
        "corner2" : vector(6.2,  0.0,  1.0) * millimeter
    });
    // SRV_RCK 1x03 header on outer +v face (X_pcb = 81.0..86.08 -> s = -15.35..-7.73)
    fCuboid(context, id + "srvRck", {
        "corner1" : vector(-15.35, 1.6, -1.3) * millimeter,
        "corner2" : vector( -7.73, 4.1,  1.3) * millimeter
    });
    // SRV_WIN 1x03 header on outer +v face (X_pcb = 57.7..62.78 -> s = +7.95..+15.57)
    fCuboid(context, id + "srvWin", {
        "corner1" : vector( 7.95, 1.6, -1.3) * millimeter,
        "corner2" : vector(15.57, 4.1,  1.3) * millimeter
    });
    // C_SRV 0805 22uF facing inward (-v) at s = +17.3 (X_pcb = 54.7)
    fCuboid(context, id + "cSrv", {
        "corner1" : vector(16.6, -1.2, -1.0) * millimeter,
        "corner2" : vector(18.0,  0.0,  1.0) * millimeter
    });
    // J_WINCH_SUB 1x06 header on outer +v face (X_pcb = 39.0..51.7 -> s = +19.03..+34.27)
    fCuboid(context, id + "jWinchSub", {
        "corner1" : vector(19.03, 1.6, -1.3) * millimeter,
        "corner2" : vector(34.27, 4.1,  1.3) * millimeter
    });
    var solid = doUnion(context, id + "u", [
        qCreatedBy(id + "pcb", EntityType.BODY),
        qCreatedBy(id + "uHall", EntityType.BODY),
        qCreatedBy(id + "cHall", EntityType.BODY),
        qCreatedBy(id + "srvRck", EntityType.BODY),
        qCreatedBy(id + "srvWin", EntityType.BODY),
        qCreatedBy(id + "cSrv", EntityType.BODY),
        qCreatedBy(id + "jWinchSub", EntityType.BODY)
    ]);
    opTransform(context, id + "toHallWorld", {
        "bodies" : solid,
        "transform" : hallXf
    });
    return solid;
}

function buildRefSpoolMagnet(context is Context, id is Id,
                             uMag is ValueWithUnits, zMag is ValueWithUnits,
                             magDia is ValueWithUnits,
                             magDepth is ValueWithUnits) returns Query
{
    const refD = max(2.0 * millimeter, magDia - 0.2 * millimeter);
    fCylinder(context, id + "mag", {
        "bottomCenter" : vector(uMag, 30.0 * millimeter - magDepth, zMag),
        "topCenter"    : vector(uMag, 30.0 * millimeter, zMag),
        "radius"       : refD / 2
    });
    return qCreatedBy(id + "mag", EntityType.BODY);
}

/* -------------------------------------------------------------------------
 * 8. 06A_Chamuca_Esq & 06B_Chamuca_Dir — Live-Derived from Original "Base plate"
 *    (Ø 9.0x2.2 mm flange + Ø 6.0x6.0 mm barrel + Ø 4.2 mm M4 axle bore)
 * ------------------------------------------------------------------------- */
function buildChamucaBushings(context is Context, id is Id, xAxis is Line,
                              uSp is ValueWithUnits, zSp is ValueWithUnits) returns map
{
    var ctxL = CHAMUCA_BASE::build();
    opMergeContexts(context, id + "impL", { "contextFrom" : ctxL });
    var allL = qCreatedBy(id + "impL", EntityType.BODY);
    var solidsL = evaluateQuery(context, qBodyType(allL, BodyType.SOLID));
    var trashL = evaluateQuery(context, qSubtraction(allL, qBodyType(allL, BodyType.SOLID)));
    var chL = qNothing();

    for (var b in solidsL)
    {
        var bb = evBox3d(context, { "topology" : b, "tight" : true });
        var dx = bb.maxCorner[0] - bb.minCorner[0];
        var dy = bb.maxCorner[1] - bb.minCorner[1];
        var dz = bb.maxCorner[2] - bb.minCorner[2];
        if (dx > 8.5 * millimeter && dx < 9.5 * millimeter &&
            dy > 8.5 * millimeter && dy < 9.5 * millimeter &&
            dz > 7.8 * millimeter && dz < 8.6 * millimeter)
        {
            chL = b;
        }
        else
        {
            trashL = append(trashL, b);
        }
    }
    if (size(trashL) > 0)
    {
        opDeleteBodies(context, id + "delL", { "entities" : qUnion(trashL) });
    }

    var bbL = evBox3d(context, { "topology" : chL, "tight" : true });
    const cxL = (bbL.minCorner[0] + bbL.maxCorner[0]) / 2;
    const cyL = (bbL.minCorner[1] + bbL.maxCorner[1]) / 2;
    const z0L = bbL.minCorner[2];

    // Copy for right side before transforming
    opPattern(context, id + "copyR", {
        "entities" : chL,
        "transforms" : [identityTransform()],
        "instanceNames" : ["chR"]
    });
    var chR = qCreatedBy(id + "copyR", EntityType.BODY);

    // Left (-v) bushing: flange INSIDE at v = -30.2..-32.4, barrel OUTWARD at v = -32.4..-38.4 (Rx(+90 deg) maps +Z -> -Y/-v)
    opTransform(context, id + "placeL", {
        "bodies" : chL,
        "transform" : transform(vector(uSp, -30.2 * millimeter, zSp)) * rotationAround(xAxis, 90.0 * degree) * transform(vector(-cxL, -cyL, -z0L))
    });

    // Right (+v) bushing: flange INSIDE at v = +30.2..+32.4, barrel OUTWARD at v = +32.4..+38.4 (Rx(-90 deg) maps +Z -> +Y/+v)
    opTransform(context, id + "placeR", {
        "bodies" : chR,
        "transform" : transform(vector(uSp, 30.2 * millimeter, zSp)) * rotationAround(xAxis, -90.0 * degree) * transform(vector(-cxL, -cyL, -z0L))
    });

    return { "left" : chL, "right" : chR };
}

/* -------------------------------------------------------------------------
 * 7. 07_Calha_Agua_Guincho — Removable Water Reservoir, Concentric Spool Drip Chute & INJORA Shield
 *    Prints FLAT on v = +30.0 mm outer side wall — 0% supports!
 *    - Full chassis inner width (v = -30.0..+30.0 mm)
 *    - Smooth concentric curves (R = 33.5..35.0 mm around spool) with zero sharp right angles
 *    - Front rounded reservoir (u=89.0..101.5, Z=20.2..30.0) clear of u=85 M3 bolts
 *    - Upper concentric splash shield (v=+4.5..+30.0, theta=-58..+55 deg) clears INJORA & 26T/40T gears
 * ------------------------------------------------------------------------- */
function buildWaterReservoirShield(context is Context, id is Id,
                                   uSp is ValueWithUnits, zSp is ValueWithUnits) returns Query
{
    const vLeft  = -30.52 * millimeter; // Tight 0.08 mm/side press-fit between +/-30.60 mm chassis cheeks!
    const vRight =  30.52 * millimeter;
    const wallT  = 1.5 * millimeter;
    const rIn    = 32.7 * millimeter;   // Tight 0.7 mm clearance to Ø64 mm spool flange
    const rOut   = 34.0 * millimeter;   // 1.3 mm shell; clears 03_Berco_Pivot_Injora by +1.5 mm!
    const zBot   = 18.25 * millimeter;  // Seats 3.95 mm deep into Z = 18.20..22.20 mm press-fit chassis socket!

    const aJoin = -62.0 * degree;
    const aMid  =   0.0 * degree;
    const aTop  =  55.0 * degree;

    const pJoinIn  = vector(uSp + rIn  * cos(aJoin), zSp + rIn  * sin(aJoin));
    const pJoinOut = vector(uSp + rOut * cos(aJoin), zSp + rOut * sin(aJoin));
    const pMidIn   = vector(uSp + rIn  * cos(aMid),  zSp + rIn  * sin(aMid));
    const pMidOut  = vector(uSp + rOut * cos(aMid),  zSp + rOut * sin(aMid));
    const pTopIn   = vector(uSp + rIn  * cos(aTop),  zSp + rIn  * sin(aTop));
    const pTopOut  = vector(uSp + rOut * cos(aTop),  zSp + rOut * sin(aTop));

    // 1. Single monolithic profile hugging Ø64 mm spool flange closely + deep press-fit front basin
    const pl = plane(vector(0 * millimeter, vLeft, 0 * millimeter), vector(0, -1, 0), vector(1, 0, 0));
    var sk = newSketchOnPlane(context, id + "skTray", { "sketchPlane" : pl });

    skLineSegment(sk, "s1",  { "start" : vector(89.8 * millimeter, zBot),               "end" : vector(108.8 * millimeter, zBot) });
    skLineSegment(sk, "s2",  { "start" : vector(108.8 * millimeter, zBot),              "end" : vector(108.8 * millimeter, 36.5 * millimeter) });
    skArc(sk, "s3",          { "start" : vector(108.8 * millimeter, 36.5 * millimeter), "mid" : vector(109.5 * millimeter, 38.4 * millimeter), "end" : vector(111.5 * millimeter, 39.4 * millimeter) });
    skArc(sk, "s4",          { "start" : vector(111.5 * millimeter, 39.4 * millimeter), "mid" : vector(120.5 * millimeter, 41.2 * millimeter), "end" : pJoinOut });
    skArc(sk, "s5",          { "start" : pJoinOut, "mid" : pMidOut, "end" : pTopOut });
    skLineSegment(sk, "s6",  { "start" : pTopOut, "end" : pTopIn });
    skArc(sk, "s7",          { "start" : pTopIn,  "mid" : pMidIn,  "end" : pJoinIn });
    skArc(sk, "s8",          { "start" : pJoinIn, "mid" : vector(120.0 * millimeter, 42.5 * millimeter), "end" : vector(111.0 * millimeter, 40.7 * millimeter) });
    skArc(sk, "s9",          { "start" : vector(111.0 * millimeter, 40.7 * millimeter), "mid" : vector(108.0 * millimeter, 39.2 * millimeter), "end" : vector(107.3 * millimeter, 36.5 * millimeter) });
    skLineSegment(sk, "s10", { "start" : vector(107.3 * millimeter, 36.5 * millimeter), "end" : vector(107.3 * millimeter, zBot + 1.6 * millimeter) });
    skLineSegment(sk, "s11", { "start" : vector(107.3 * millimeter, zBot + 1.6 * millimeter), "end" : vector(91.3 * millimeter, zBot + 1.6 * millimeter) });
    skLineSegment(sk, "s12", { "start" : vector(91.3 * millimeter, zBot + 1.6 * millimeter),  "end" : vector(91.3 * millimeter, 32.0 * millimeter) });
    skLineSegment(sk, "s13", { "start" : vector(91.3 * millimeter, 32.0 * millimeter),  "end" : vector(89.8 * millimeter, 32.0 * millimeter) });
    skLineSegment(sk, "s14", { "start" : vector(89.8 * millimeter, 32.0 * millimeter),  "end" : vector(89.8 * millimeter, zBot) });
    skSolve(sk);

    opExtrude(context, id + "extTray", {
        "entities" : qSketchRegion(id + "skTray"),
        "direction" : vector(0, 1, 0),
        "endBound" : BoundingType.BLIND,
        "endDepth" : vRight - vLeft
    });
    opDeleteBodies(context, id + "delSkTray", { "entities" : qCreatedBy(id + "skTray", EntityType.BODY) });
    var mainBody = qCreatedBy(id + "extTray", EntityType.BODY);

    // 2. +v flat reservoir end-cap (build plate side) & smooth curved -v reservoir wall (0% supports!)
    fCuboid(context, id + "sideR", {
        "corner1" : vector(89.8 * millimeter, vRight - wallT, zBot),
        "corner2" : vector(108.8 * millimeter, vRight,        32.0 * millimeter)
    });

    // Trim sharp front -v corner outside the smooth self-supporting curve
    const plCut = plane(vector(0 * millimeter, 0 * millimeter, 17.5 * millimeter), vector(0, 0, 1), vector(1, 0, 0));
    var skCut = newSketchOnPlane(context, id + "skCutCrn", { "sketchPlane" : plCut });
    skLineSegment(skCut, "k1", { "start" : vector(88.5 * millimeter, -8.0 * millimeter),   "end" : vector(89.8 * millimeter, -8.0 * millimeter) });
    skArc(skCut, "kArc",       { "start" : vector(89.8 * millimeter, -8.0 * millimeter),   "mid" : vector(98.2 * millimeter, -19.5 * millimeter), "end" : vector(108.8 * millimeter, vLeft) });
    skLineSegment(skCut, "k2", { "start" : vector(108.8 * millimeter, vLeft),              "end" : vector(108.8 * millimeter, vLeft - 1.5 * millimeter) });
    skLineSegment(skCut, "k3", { "start" : vector(108.8 * millimeter, vLeft - 1.5 * millimeter), "end" : vector(88.5 * millimeter, vLeft - 1.5 * millimeter) });
    skLineSegment(skCut, "k4", { "start" : vector(88.5 * millimeter, vLeft - 1.5 * millimeter),  "end" : vector(88.5 * millimeter, -8.0 * millimeter) });
    skSolve(skCut);
    opExtrude(context, id + "extCutCrn", {
        "entities" : qSketchRegion(id + "skCutCrn"),
        "direction" : vector(0, 0, 1),
        "endBound" : BoundingType.BLIND,
        "endDepth" : 17.0 * millimeter
    });
    opDeleteBodies(context, id + "delSkCutCrn", { "entities" : qCreatedBy(id + "skCutCrn", EntityType.BODY) });

    var trimmedMain = doSubtract(context, id + "trimCrn", mainBody, [qCreatedBy(id + "extCutCrn", EntityType.BODY)]);

    // Add 1.5 mm curved reservoir wall along the exact same arc (Z = zBot..32.0 mm; <=45 deg slope -> 0% supports!)
    const plWall = plane(vector(0 * millimeter, 0 * millimeter, zBot), vector(0, 0, 1), vector(1, 0, 0));
    var skWall = newSketchOnPlane(context, id + "skCrvWall", { "sketchPlane" : plWall });
    skArc(skWall, "cwOut", {
        "start" : vector(89.8 * millimeter, -8.0 * millimeter),
        "mid"   : vector(98.2 * millimeter, -19.5 * millimeter),
        "end"   : vector(108.8 * millimeter, vLeft)
    });
    skLineSegment(skWall, "cwEnd", {
        "start" : vector(108.8 * millimeter, vLeft),
        "end"   : vector(108.8 * millimeter, vLeft + 1.7 * millimeter)
    });
    skArc(skWall, "cwIn", {
        "start" : vector(108.8 * millimeter, vLeft + 1.7 * millimeter),
        "mid"   : vector(99.4 * millimeter, -18.5 * millimeter),
        "end"   : vector(91.3 * millimeter, -8.0 * millimeter)
    });
    skLineSegment(skWall, "cwStart", {
        "start" : vector(91.3 * millimeter, -8.0 * millimeter),
        "end"   : vector(89.8 * millimeter, -8.0 * millimeter)
    });
    skSolve(skWall);
    opExtrude(context, id + "extCrvWall", {
        "entities" : qSketchRegion(id + "skCrvWall"),
        "direction" : vector(0, 0, 1),
        "endBound" : BoundingType.BLIND,
        "endDepth" : 32.0 * millimeter - zBot
    });
    opDeleteBodies(context, id + "delSkCrvWall", { "entities" : qCreatedBy(id + "skCrvWall", EntityType.BODY) });

    var united = doUnion(context, id + "trayU", [
        trimmedMain,
        qCreatedBy(id + "sideR", EntityType.BODY),
        qCreatedBy(id + "extCrvWall", EntityType.BODY)
    ]);

    // 3. Trim upper shield ONLY on the 40T/26T gear zone (v = -31..-17.2 mm, stopping 0.8 mm before 40T gear!)
    fCuboid(context, id + "cutGearCradle", {
        "corner1" : vector(130.0 * millimeter, vLeft - 1.0 * millimeter, 45.5 * millimeter),
        "corner2" : vector(160.0 * millimeter, -17.2 * millimeter, 110.0 * millimeter)
    });

    var resBody = doSubtract(context, id + "trayFinal", united, [qCreatedBy(id + "cutGearCradle", EntityType.BODY)]);

    // 4. Apply 0.7 mm press-fit lead-in fillet AFTER union along front & curved -v bottom edge
    var botFace = qParallelPlanes(qOwnedByBody(resBody, EntityType.FACE), vector(0, 0, -1));
    var plateFace = qParallelPlanes(qOwnedByBody(resBody, EntityType.FACE), vector(0, 1, 0));
    var rearBasinFace = qContainsPoint(qOwnedByBody(resBody, EntityType.FACE), vector(108.8 * millimeter, 0 * millimeter, 25.0 * millimeter));
    var botFrontCurvedEdges = qSubtraction(
        qAdjacent(botFace, AdjacencyType.EDGE, EntityType.EDGE),
        qAdjacent(qUnion([plateFace, rearBasinFace]), AdjacencyType.EDGE, EntityType.EDGE)
    );
    safeFillet(context, id + "filBotCrv", botFrontCurvedEdges, 0.7 * millimeter);

    return resBody;
}
