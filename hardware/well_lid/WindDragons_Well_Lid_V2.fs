FeatureScript 3112;
import(path : "onshape/std/common.fs", version : "3112.0");
CHAMUCA_BASE::import(path : "34e4bc7db4efc1c7152a0196", version : "");

/*
 * WindDragons Rover — Redesigned Support-Free Modular Anchor Well Lid V2 + Elevated GY-BNO055 IMU Mount
 *
 * Drop-In Coordinate Convention (matches original "Anchor Well Lid Large" in "Assembly Completa"):
 *   - Circular axis at (0, 0); Z_world = Z_local + 20.00 mm (rotated 145.25 deg around Z in Assembly Completa)
 *   - Mating buoy well tube : ID = Ø 104.0 mm, OD = Ø 110.0 mm, flat seat at Z_local = 80.0 mm (Z_world = 100.0 mm)
 *   - 4x M3 mounting bosses : PCD = Ø 117.91 mm (R = 58.96 mm) at (38.8, -44.4), (-44.4, -38.8), (-38.8, 44.4), (44.4, 38.8)
 *   - Pulley (poleia guincho): Ø 30.0 x 11.70 mm (Ø 4.3 mm easy press-fit bore) + 2x Chamuca bushings (Ø 4.2 mm bore, Ø 6.0 mm barrel in Ø 6.2 mm tower bosses) at X = -13.0, Z_local = 130.0 mm
 *   - Central rope guide    : vertical axis at (0, 0), Z_local = 98.0..115.0 mm
 *   - Pivot arm hinge       : Ø 4.2 mm shaft along Y at X = 56.0, Z_local = 91.0 mm (Ø 4.3 mm outer Base bore, Ø 5.0 mm inner Arm bore), 6.6 mm central slot
 *   - Limit-switch holes    : Ø 3.0 mm along Y at (68.0, 70.0) and (94.0, 80.0), mounting face Y = -7.25 mm
 *   - Elevated GY-BNO055 IMU: 21.4 x 13.4 mm horizontal cradle at Z_local = 152.0 mm (Z_world = 172.0 mm),
 *                             > 103..180 mm clear of all servos & thruster motor; splash cap top at Z_world = 181.5 mm
 *                             (5.5 mm below buoy outer top rim at Z_world = 187.0 mm)
 *
 * Support-Free 3D-Printable Parts Produced:
 *   01_Well_Lid_Base          : Print UPSIDE-DOWN (Z = 100 mm flat on bed) — 0% supports (integrates limit-switch bracket)
 *   02A_Torre_Poleia_IMU_Corpo: Print UPRIGHT (Z = 100 mm flat on bed) — 0% supports, 45-deg Chamuca bosses & 45-deg tube seat, bolts onto Base with 4x M3
 *   02B_Torre_Poleia_IMU_Tubo : Print UPSIDE-DOWN (Z = 115 mm flat on bed) — 0% supports, captive central rope-guide tube w/ 45-deg collar
 *   03_Poleia_Guincho         : Print FLAT on side face (Y = -5.85 mm) — 0% supports, Ø 30 x 11.7 mm w/ Ø 4.3 mm bore (with Chamucas)
 *   03B/03C_Chamuca_Poleia    : Live-derived flanged shaft bushings (Ø 4.2 mm bore, Ø 9.0x2.2 flange INSIDE, Ø 6.0x6.0 barrel OUTWARD)
 *   04_Tampa_IMU              : Print UPSIDE-DOWN (Z = 164.0 mm flat on bed) — 0% supports, snaps over IMU cradle
 *   05_Batente_Ancora         : Print UPSIDE-DOWN (Z = 95.3 mm flat on bed) — 0% supports, Ø 5.0 mm bore on Ø 4.2 mm shaft (no bushings)
 */

export const SPIGOT_CLR_BOUNDS = { (millimeter) : [0.05, 0.25, 0.80] } as LengthBoundSpec;
export const WELL_RISER_BOUNDS = { (millimeter) : [0.0, 35.0, 45.0] } as LengthBoundSpec;
export const IMU_LEN_BOUNDS    = { (millimeter) : [18.0, 21.4, 28.0] } as LengthBoundSpec;
export const IMU_WID_BOUNDS    = { (millimeter) : [10.0, 13.4, 20.0] } as LengthBoundSpec;
export const ARM_TILT_BOUNDS   = { (degree) : [-20.0, 0.0, 4.0] } as AngleBoundSpec;

annotation { "Feature Type Name" : "WindDragons Well Lid V2 (IMU)" }
export const windDragonsWellLidV2 = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Spigot Radial Clearance (to 134mm Tube)" }
        isLength(definition.spigotClr, SPIGOT_CLR_BOUNDS);

        annotation { "Name" : "Integrated Well Riser Height (35mm for Z=85 fixed well)" }
        isLength(definition.riserHeight, WELL_RISER_BOUNDS);

        annotation { "Name" : "GY-BNO055 Pocket Length (X)" }
        isLength(definition.imuLen, IMU_LEN_BOUNDS);

        annotation { "Name" : "GY-BNO055 Pocket Width (Y)" }
        isLength(definition.imuWid, IMU_WID_BOUNDS);

        annotation { "Name" : "Include Winch Pulley (03_Poleia_Guincho)", "Default" : true }
        definition.includePulley is boolean;

        annotation { "Name" : "Include Pulley Chamuca Bushings (03B/03C)", "Default" : true }
        definition.includeChamuca is boolean;

        annotation { "Name" : "Include IMU Splash Cover (04_Tampa_IMU)", "Default" : true }
        definition.includeImuCover is boolean;

        annotation { "Name" : "Flip IMU Opening to Back (-X instead of +X)", "Default" : false }
        definition.flipImuOpening is boolean;

        annotation { "Name" : "Include Anchor Stop Arm (05_Batente_Ancora)", "Default" : true }
        definition.includeStopArm is boolean;

        annotation { "Name" : "Stop Arm Tilt Angle (-18=Rest, 0=Pressed)" }
        isAngle(definition.armTilt, ARM_TILT_BOUNDS);

        annotation { "Name" : "Show Limit Switch Mockup (06_Fim_Curso_Ref)", "Default" : true }
        definition.showSwitchRef is boolean;

        annotation { "Name" : "Include Well O-Ring (07_Oring_Poco_134x2p5)", "Default" : true }
        definition.includeWellOring is boolean;
    }
    {
        // Shared interface constants (enlarged Ø 134 / Ø 140 mm well; in Assembly_Completa_V2 Z_world = Z_local + 40.0 mm)
        // Lowering fixed quadrant well wall to Z_world=85 mm (Z_local=45 mm) & integrating the 35 mm riser into
        // 01_Well_Lid_Base keeps the sealed anchor pocket at Z_world=0..129.5 mm while freeing +7.4 mm continuous
        // 3D clearance to insert/remove well winch <1> through the top hatch when the lid is unbolted!
        const zRimSeat    = 80.0 * millimeter - definition.riserHeight; // 45.0 mm -> Z_world = 85.0 mm
        const zSpigotBot  = zRimSeat - 13.0 * millimeter;               // 32.0 mm -> Z_world = 72.0 mm (13 mm seal overlap)
        const zFrustumBot = zRimSeat + 11.0 * millimeter;               // 56.0 mm -> Z_world = 96.0 mm (tapers above O-ring flange)
        const zFrustumTop = 94.0 * millimeter;                          // Z_world = 134.0 mm
        const zTopDeck    = 100.0 * millimeter;                         // Z_world = 140.0 mm (unchanged)

        const rTubeID    = 67.0 * millimeter;              // Ø 134.0 mm enlarged well tube (+30 mm Ø)
        const rSpigotOut = rTubeID - definition.spigotClr; // 66.75 mm -> Ø 133.5 mm
        const rSpigotIn  = rSpigotOut - 2.5 * millimeter;  // 64.25 mm -> Ø 128.5 mm (clears Ø 126 mm sand anchor!)
        const rRimOut    = 70.0 * millimeter;              // Ø 140.0 mm
        const rDeckOut   = 44.0 * millimeter;              // Ø 88.0 mm (conical taper matching anchor lid, seats Torre_Poleia_IMU)

        // Exact 4x M3 mounting bosses at R = 74.00 mm (matching Q1..Q4 bosses at 6.399 + k*90 deg rotated -145.25 deg)
        const lugPts = [
            vector( 48.693 * millimeter, -55.722 * millimeter),
            vector(-55.722 * millimeter, -48.693 * millimeter),
            vector(-48.693 * millimeter,  55.722 * millimeter),
            vector( 55.722 * millimeter,  48.693 * millimeter)
        ];

        const towerBolts = [
            vector(-29.0 * millimeter, -15.5 * millimeter),
            vector(-29.0 * millimeter,  15.5 * millimeter),
            vector(  4.5 * millimeter, -17.0 * millimeter),
            vector(  4.5 * millimeter,  17.0 * millimeter)
        ];

        const hingeX = 56.0 * millimeter; // Tucked inward to fuse solidly into R=44..49.5 mm conical top deck
        const hingeZ = 91.0 * millimeter;

        const imuCx    = -12.0 * millimeter; // Centered symmetrically over closed [-30.5..+6.5] splash-proof tower!
        const imuFloor = 154.5 * millimeter; // Z_world = 194.5 mm (+7.5 mm clear below Top_Clamp_Lid; clears teardrop roof)

        // 1. Main Well Lid Cap (01_Well_Lid_Base)
        var lidBase = buildWellLidBase(context, id + "base",
            zSpigotBot, zRimSeat, zFrustumBot, zFrustumTop, zTopDeck,
            rSpigotOut, rSpigotIn, rRimOut, rDeckOut,
            lugPts, towerBolts, hingeX, hingeZ);
        nameAndColor(context, lidBase, "01_Well_Lid_Base", color(0.92, 0.45, 0.12));

        // 2. Bolt-On Pulley Tower Body + Captive Central Rope Guide Tube + Elevated 90-deg Rotated GY-BNO055 Cradle
        var towerParts = buildPulleyImuTower(context, id + "tower",
            zTopDeck, towerBolts, definition.includeChamuca,
            imuCx, imuFloor, definition.imuLen, definition.imuWid, definition.flipImuOpening);
        nameAndColor(context, towerParts.body, "02A_Torre_Poleia_IMU_Corpo", color(0.20, 0.24, 0.29));
        nameAndColor(context, towerParts.tube, "02B_Torre_Poleia_IMU_Tubo",  color(0.38, 0.56, 0.72));

        // 3. Support-Free Winch Rope Pulley (03_Poleia_Guincho — Ø 4.3 mm bore w/ Chamucas, or Ø 5.0 mm without)
        if (definition.includePulley)
        {
            var pulley = buildWinchPulley(context, id + "pulley", definition.includeChamuca);
            nameAndColor(context, pulley, "03_Poleia_Guincho", color(0.92, 0.68, 0.16));
        }

        // 3B/3C. Live-Derived Chamuca Flanged Bushings on Pulley Axle (Ø 4.2 mm bore, flange INSIDE, Ø 6.0 mm barrel OUTWARD)
        if (definition.includeChamuca)
        {
            var chamucas = buildPulleyChamucas(context, id + "chamuca");
            nameAndColor(context, chamucas.left,  "03B_Chamuca_Poleia_Esq", color(0.86, 0.28, 0.24));
            nameAndColor(context, chamucas.right, "03C_Chamuca_Poleia_Dir", color(0.86, 0.28, 0.24));
        }

        // 4. Snap-On 90-deg Rotated IMU Splash Cover (04_Tampa_IMU)
        if (definition.includeImuCover)
        {
            var imuCap = buildImuCover(context, id + "imuCap",
                imuCx, imuFloor, definition.imuLen, definition.imuWid, definition.flipImuOpening);
            nameAndColor(context, imuCap, "04_Tampa_IMU", color(0.88, 0.90, 0.93));
        }

        // 5. Support-Free Anchor Haul Cut-Off Pivot Arm (05_Batente_Ancora — print UPSIDE-DOWN on Z=94.5 mm)
        if (definition.includeStopArm)
        {
            var stopArm = buildAnchorStopArm(context, id + "stopArm", hingeX, hingeZ, definition.armTilt);
            nameAndColor(context, stopArm, "05_Batente_Ancora", color(0.16, 0.68, 0.44));
        }

        // 6. Reference Standard Microswitch Mockup (06_Fim_Curso_Ref — mounted on 03_Suporte_Fim_Curso holes)
        if (definition.showSwitchRef)
        {
            var swRef = buildLimitSwitchRef(context, id + "swRef", hingeX);
            nameAndColor(context, swRef, "06_Fim_Curso_Ref", color(0.82, 0.14, 0.14));
        }

        // 7. Axial Face-Seal O-Ring (07_Oring_Poco_134x2p5 — standard Ø134 x 2.5 mm NBR/Silicone or TPU 90A)
        //    Seated inside 01_Well_Lid_Base gland (R=66.75..70.15, Z_local=45.00..46.90 mm -> 0.60 mm / 24% preload
        //    against flat Z_world=85.00 mm fixed well rim!)
        if (definition.includeWellOring)
        {
            var wellOring = buildWellOring(context, id + "wellOring", zRimSeat, rSpigotOut);
            nameAndColor(context, wellOring, "07_Oring_Poco_134x2p5", color(0.82, 0.16, 0.12));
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

function sketchRoundedRect(sk is Sketch,
                           xMin is ValueWithUnits, xMax is ValueWithUnits,
                           yMin is ValueWithUnits, yMax is ValueWithUnits,
                           r is ValueWithUnits)
{
    const k45 = r * 0.7071067811865476;
    const xL  = xMin + r;
    const xR  = xMax - r;
    const yB  = yMin + r;
    const yT  = yMax - r;

    skLineSegment(sk, "s1", { "start" : vector(xL,   yMin), "end" : vector(xR,   yMin) });
    skArc(sk, "a1",         { "start" : vector(xR,   yMin), "mid" : vector(xR + k45, yB - k45), "end" : vector(xMax, yB) });
    skLineSegment(sk, "s2", { "start" : vector(xMax, yB),   "end" : vector(xMax, yT) });
    skArc(sk, "a2",         { "start" : vector(xMax, yT),   "mid" : vector(xR + k45, yT + k45), "end" : vector(xR,   yMax) });
    skLineSegment(sk, "s3", { "start" : vector(xR,   yMax), "end" : vector(xL,   yMax) });
    skArc(sk, "a3",         { "start" : vector(xL,   yMax), "mid" : vector(xL - k45, yT + k45), "end" : vector(xMin, yT) });
    skLineSegment(sk, "s4", { "start" : vector(xMin, yT),   "end" : vector(xMin, yB) });
    skArc(sk, "a4",         { "start" : vector(xMin, yB),   "mid" : vector(xL - k45, yB - k45), "end" : vector(xL,   yMin) });
}

/*
 * Part 01: 01_Well_Lid_Base (Print UPSIDE-DOWN with Z = 100 mm flat on build plate — 0% supports)
 */
function buildWellLidBase(context is Context, id is Id,
                          zSpigotBot is ValueWithUnits, zRimSeat is ValueWithUnits,
                          zFrustumBot is ValueWithUnits, zFrustumTop is ValueWithUnits,
                          zTopDeck is ValueWithUnits,
                          rSpigotOut is ValueWithUnits, rSpigotIn is ValueWithUnits,
                          rRimOut is ValueWithUnits, rDeckOut is ValueWithUnits,
                          lugPts is array, towerBolts is array,
                          hingeX is ValueWithUnits, hingeZ is ValueWithUnits) returns Query
{
    // Outer shell: spigot w/ 1.5 mm lead-in bevel + Ø140 integrated riser wall + 45-deg flared O-ring retaining flange
    //              + 45-deg frustum + Ø124 flat top deck (100% 0% supports when printed UPSIDE-DOWN on Z=100 mm!)
    const rFlangeOut = rRimOut + 1.75 * millimeter; // 71.75 mm -> 1.60 mm thick outer O-ring retaining lip (R=70.15..71.75)
    fCone(context, id + "spigLead", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zSpigotBot),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, zSpigotBot + 1.5 * millimeter),
        "bottomRadius" : rSpigotOut - 1.5 * millimeter,
        "topRadius" : rSpigotOut
    });
    fCylinder(context, id + "spigCyl", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zSpigotBot + 1.5 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, zRimSeat + 2.5 * millimeter),
        "radius" : rSpigotOut
    });
    fCylinder(context, id + "flangeCyl", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zRimSeat),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, zRimSeat + 4.0 * millimeter),
        "radius" : rFlangeOut
    });
    fCone(context, id + "flangeFlare", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zRimSeat + 4.0 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, zRimSeat + 5.75 * millimeter),
        "bottomRadius" : rFlangeOut,
        "topRadius" : rRimOut
    });
    fCylinder(context, id + "rimCyl", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zRimSeat),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, zFrustumBot),
        "radius" : rRimOut
    });
    fCone(context, id + "frustum", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zFrustumBot),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, zFrustumTop),
        "bottomRadius" : rRimOut,
        "topRadius" : rDeckOut
    });
    fCylinder(context, id + "topCyl", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zFrustumTop),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, zTopDeck),
        "radius" : rDeckOut
    });

    var outerParts = [
        qCreatedBy(id + "spigLead", EntityType.BODY),
        qCreatedBy(id + "spigCyl", EntityType.BODY),
        qCreatedBy(id + "flangeCyl", EntityType.BODY),
        qCreatedBy(id + "flangeFlare", EntityType.BODY),
        qCreatedBy(id + "rimCyl", EntityType.BODY),
        qCreatedBy(id + "frustum", EntityType.BODY),
        qCreatedBy(id + "topCyl", EntityType.BODY)
    ];

    // 4x M3 mounting lugs with clean 45-deg self-supporting upside-down ramps fused into rimCyl (0% supports, zero floating apex!)
    const lugR = 5.5 * millimeter;
    for (var i = 0; i < 4; i += 1)
    {
        const lx = lugPts[i][0];
        const ly = lugPts[i][1];
        const rCenter = norm(vector(lx, ly));
        const ux = lx / rCenter;
        const uy = ly / rCenter;
        const ur = vector(ux, uy, 0);
        const n = vector(uy, -ux, 0); // n x ur = (0, 0, +1) -> sketch (u,v) = (r, z)

        const rOuterTip = rCenter + lugR + 0.5 * millimeter;
        const rRampIn   = 58.0 * millimeter; // Buried cleanly inside cone wall (R_cone(71)=59.7 > 58.0 > R_cav(71)=55.3)
        const rampH     = rOuterTip - rRampIn;
        const zRampTop  = min(zTopDeck, zRimSeat + 4.0 * millimeter + rampH);

        // Tall rounded lug column (stem + cylinder) intersected with exact 45-deg self-supporting wedge
        fCylinder(context, id + ("lugCyl" ~ i), {
            "bottomCenter" : vector(lx, ly, zRimSeat),
            "topCenter"    : vector(lx, ly, zRampTop + 1.0 * millimeter),
            "radius"       : lugR
        });
        var skStem = newSketchOnPlane(context, id + ("lugStemSk" ~ i), {
            "sketchPlane" : plane(vector(0, 0, 0) * millimeter - lugR * n, n, ur)
        });
        skPolyline(skStem, "st", {
            "points" : [
                vector(56.0 * millimeter, zRimSeat),
                vector(rCenter,           zRimSeat),
                vector(rCenter,           zRampTop + 1.0 * millimeter),
                vector(56.0 * millimeter, zRampTop + 1.0 * millimeter),
                vector(56.0 * millimeter, zRimSeat)
            ]
        });
        skSolve(skStem);
        opExtrude(context, id + ("lugStem" ~ i), {
            "entities" : qSketchRegion(id + ("lugStemSk" ~ i)),
            "direction" : n,
            "endBound" : BoundingType.BLIND,
            "endDepth" : 2 * lugR
        });
        opDeleteBodies(context, id + ("delLugStemSk" ~ i), {
            "entities" : qCreatedBy(id + ("lugStemSk" ~ i), EntityType.BODY)
        });
        var lugRaw = doUnion(context, id + ("lugRawU" ~ i), [
            qCreatedBy(id + ("lugCyl" ~ i), EntityType.BODY),
            qCreatedBy(id + ("lugStem" ~ i), EntityType.BODY)
        ]);

        var skRamp = newSketchOnPlane(context, id + ("lugSk" ~ i), {
            "sketchPlane" : plane(vector(0, 0, 0) * millimeter - (lugR + 1.0 * millimeter) * n, n, ur)
        });
        skPolyline(skRamp, "ear", {
            "points" : [
                vector(56.0 * millimeter, zRimSeat),
                vector(rOuterTip,         zRimSeat),
                vector(rOuterTip,         zRimSeat + 4.0 * millimeter),
                vector(rRampIn,           zRampTop),
                vector(56.0 * millimeter, zRampTop),
                vector(56.0 * millimeter, zRimSeat)
            ]
        });
        skSolve(skRamp);
        opExtrude(context, id + ("lugMask" ~ i), {
            "entities" : qSketchRegion(id + ("lugSk" ~ i)),
            "direction" : n,
            "endBound" : BoundingType.BLIND,
            "endDepth" : 2 * (lugR + 1.0 * millimeter)
        });
        opDeleteBodies(context, id + ("delLugSk" ~ i), {
            "entities" : qCreatedBy(id + ("lugSk" ~ i), EntityType.BODY)
        });
        opBoolean(context, id + ("lugTrim" ~ i), {
            "operationType" : BooleanOperationType.INTERSECTION,
            "tools" : qUnion([lugRaw, qCreatedBy(id + ("lugMask" ~ i), EntityType.BODY)])
        });
        outerParts = append(outerParts, qUnion([lugRaw, qCreatedBy(id + ("lugTrim" ~ i), EntityType.BODY)]));
    }

    var outerSolid = doUnion(context, id + "outerU", outerParts);

    // Add +X sculpted pivot hinge (Y = -8.25..+8.25 flush with swWeb, R5.5 rounded nose, 45-deg cone blend, 0% supports)
    var hingeBlk = makeRoundedBoxZ(context, id + "hingeBlk",
        38.0 * millimeter, hingeX + 5.5 * millimeter,
        -8.25 * millimeter, 8.25 * millimeter,
        70.0 * millimeter, zTopDeck, 5.5 * millimeter);

    const hPl = plane(vector(0 * millimeter, -10.0 * millimeter, 0 * millimeter), vector(0, -1, 0), vector(1, 0, 0));
    var skHinge = newSketchOnPlane(context, id + "skHinge", { "sketchPlane" : hPl });
    skPolyline(skHinge, "prof", {
        "points" : [
            vector(38.0 * millimeter, 70.0 * millimeter),
            vector(48.0 * millimeter, 70.0 * millimeter),
            vector(hingeX + 5.5 * millimeter, hingeZ - 5.0 * millimeter),
            vector(hingeX + 6.5 * millimeter, hingeZ - 5.0 * millimeter),
            vector(hingeX + 6.5 * millimeter, zTopDeck),
            vector(38.0 * millimeter, zTopDeck),
            vector(38.0 * millimeter, 70.0 * millimeter)
        ]
    });
    skSolve(skHinge);
    opExtrude(context, id + "extHingeMask", {
        "entities" : qSketchRegion(id + "skHinge"),
        "direction" : vector(0, 1, 0),
        "endBound" : BoundingType.BLIND,
        "endDepth" : 20.0 * millimeter
    });
    opDeleteBodies(context, id + "delSkHinge", {
        "entities" : qCreatedBy(id + "skHinge", EntityType.BODY)
    });
    opBoolean(context, id + "hingeBox", {
        "operationType" : BooleanOperationType.INTERSECTION,
        "tools" : qUnion([hingeBlk, qCreatedBy(id + "extHingeMask", EntityType.BODY)])
    });
    var hingeSculpted = qUnion([hingeBlk, qCreatedBy(id + "hingeBox", EntityType.BODY)]);

    // Integrated limit-switch bracket web (Y = -8.25..-5.25 mm, flush on Z = 100 mm build plate, ramped 0% supports!)
    const dxSw = hingeX - 54.0 * millimeter;
    const swPl = plane(vector(0 * millimeter, -5.25 * millimeter, 0 * millimeter), vector(0, -1, 0), vector(1, 0, 0));
    var skSwWeb = newSketchOnPlane(context, id + "skSwWeb", { "sketchPlane" : swPl });
    skPolyline(skSwWeb, "web", {
        "points" : [
            vector(42.0 * millimeter, zTopDeck),
            vector(81.0 * millimeter + dxSw, zTopDeck),
            vector(98.0 * millimeter + dxSw, 84.5 * millimeter),
            vector(98.0 * millimeter + dxSw, 75.5 * millimeter),
            vector(74.5 * millimeter + dxSw, 65.5 * millimeter),
            vector(56.0 * millimeter, 65.5 * millimeter),
            vector(42.0 * millimeter, 80.0 * millimeter),
            vector(42.0 * millimeter, zTopDeck)
        ]
    });
    skSolve(skSwWeb);
    opExtrude(context, id + "extSwWeb", {
        "entities" : qSketchRegion(id + "skSwWeb"),
        "direction" : vector(0, -1, 0),
        "endBound" : BoundingType.BLIND,
        "endDepth" : 3.0 * millimeter
    });
    opDeleteBodies(context, id + "delSkSwWeb", {
        "entities" : qCreatedBy(id + "skSwWeb", EntityType.BODY)
    });

    var outerWithHinge = doUnion(context, id + "addHinge", [
        outerSolid,
        hingeSculpted,
        qCreatedBy(id + "extSwWeb", EntityType.BODY)
    ]);

    // Carve inner cavity AFTER adding hinge & bracket so interior cone stays 100% smooth (zero protrusion!)
    const zCavConeBot = zFrustumBot + 3.0 * millimeter; // 59.0 mm -> clears Ø126 mm anchor cylinder up to Z_world = 99 mm
    const rCavTop = rDeckOut - 5.75 * millimeter;       // 38.25 mm
    fCylinder(context, id + "cavBot", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zSpigotBot - 1.0 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, zCavConeBot),
        "radius" : rSpigotIn
    });
    fCone(context, id + "cavMid", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zCavConeBot),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, zFrustumTop),
        "bottomRadius" : rSpigotIn,
        "topRadius" : rCavTop
    });
    fCylinder(context, id + "cavTop", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zFrustumTop),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, zTopDeck - 3.0 * millimeter),
        "radius" : rCavTop
    });
    var cavSolid = doUnion(context, id + "cavU", [
        qCreatedBy(id + "cavBot", EntityType.BODY),
        qCreatedBy(id + "cavMid", EntityType.BODY),
        qCreatedBy(id + "cavTop", EntityType.BODY)
    ]);

    var solidWithHinge = doSubtract(context, id + "hollow", outerWithHinge, [cavSolid]);

    // All cutouts in 01_Well_Lid_Base
    var cuts = [];

    // 1. Pivot arm central slot (6.6 mm wide, Y=[-3.3..+3.3], X=[30..hingeX+8], Z=[80..97.4] -> clears reinforced Ø5.0 bore arm & keeps Z=45..80 solid!)
    fCuboid(context, id + "pivSlot", {
        "corner1" : vector(30.0 * millimeter, -3.3 * millimeter, hingeZ - 11.0 * millimeter),
        "corner2" : vector(hingeX + 8.0 * millimeter, 3.3 * millimeter, zTopDeck - 2.6 * millimeter)
    });
    cuts = append(cuts, qCreatedBy(id + "pivSlot", EntityType.BODY));

    // 2. Integrated limit-switch mounting holes (Ø3.0 mm along Y at (68+dx, 70) & (94+dx, 80))
    fCylinder(context, id + "hSw1", {
        "bottomCenter" : vector(68.0 * millimeter + dxSw, -9.5 * millimeter, 70.0 * millimeter),
        "topCenter"    : vector(68.0 * millimeter + dxSw, -4.5 * millimeter, 70.0 * millimeter),
        "radius"       : 1.5 * millimeter
    });
    cuts = append(cuts, qCreatedBy(id + "hSw1", EntityType.BODY));

    fCylinder(context, id + "hSw2", {
        "bottomCenter" : vector(94.0 * millimeter + dxSw, -9.5 * millimeter, 80.0 * millimeter),
        "topCenter"    : vector(94.0 * millimeter + dxSw, -4.5 * millimeter, 80.0 * millimeter),
        "radius"       : 1.5 * millimeter
    });
    cuts = append(cuts, qCreatedBy(id + "hSw2", EntityType.BODY));

    // 3. Pivot hinge pin through-bore (Ø 4.3 mm outer bore for Ø 4.2 mm shaft — no bushings)
    fCylinder(context, id + "hingeBore", {
        "bottomCenter" : vector(hingeX, -20.0 * millimeter, hingeZ),
        "topCenter" : vector(hingeX, 20.0 * millimeter, hingeZ),
        "radius" : 2.15 * millimeter
    });
    cuts = append(cuts, qCreatedBy(id + "hingeBore", EntityType.BODY));

    // 4. 4x M3 mounting lug through-bores (Ø 3.5 mm) + top screw-head access pockets (Ø 6.8 mm down to Z=84)
    for (var i = 0; i < 4; i += 1)
    {
        const lx = lugPts[i][0];
        const ly = lugPts[i][1];
        fCylinder(context, id + ("lugBore" ~ i), {
            "bottomCenter" : vector(lx, ly, zRimSeat - 2.0 * millimeter),
            "topCenter" : vector(lx, ly, zTopDeck + 2.0 * millimeter),
            "radius" : 1.75 * millimeter
        });
        cuts = append(cuts, qCreatedBy(id + ("lugBore" ~ i), EntityType.BODY));

        fCylinder(context, id + ("lugCbore" ~ i), {
            "bottomCenter" : vector(lx, ly, zRimSeat + 4.0 * millimeter),
            "topCenter" : vector(lx, ly, zTopDeck + 2.0 * millimeter),
            "radius" : 3.4 * millimeter
        });
        cuts = append(cuts, qCreatedBy(id + ("lugCbore" ~ i), EntityType.BODY));
    }

    // 5. Central rope through-bore (Ø 4.0 mm) + Ø 9.4 mm x 2.0 mm alignment recess for 02B_Torre_Poleia_IMU_Tubo
    fCylinder(context, id + "ropeBore", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zTopDeck - 5.0 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, zTopDeck + 2.0 * millimeter),
        "radius" : 2.0 * millimeter
    });
    cuts = append(cuts, qCreatedBy(id + "ropeBore", EntityType.BODY));

    fCylinder(context, id + "ropeSeat", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zTopDeck - 2.0 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, zTopDeck + 2.0 * millimeter),
        "radius" : 4.7 * millimeter
    });
    cuts = append(cuts, qCreatedBy(id + "ropeSeat", EntityType.BODY));

    // 6. 4x M3 bolt holes for 02A_Torre_Poleia_IMU_Corpo (Ø 3.4 mm through-holes)
    for (var i = 0; i < 4; i += 1)
    {
        fCylinder(context, id + ("tb" ~ i), {
            "bottomCenter" : vector(towerBolts[i][0], towerBolts[i][1], zTopDeck - 5.0 * millimeter),
            "topCenter" : vector(towerBolts[i][0], towerBolts[i][1], zTopDeck + 2.0 * millimeter),
            "radius" : 1.7 * millimeter
        });
        cuts = append(cuts, qCreatedBy(id + ("tb" ~ i), EntityType.BODY));
    }

    // 7. Axial Face-Seal O-Ring Gland recessed into Z = zRimSeat seat face (0% supports — faces UP when printed upside-down!)
    //    R = [66.75, 70.15] mm (W = 3.40 mm), depth = 1.90 mm (Z = zRimSeat .. zRimSeat + 1.90) w/ 0.35 mm entry chamfer.
    //    Fits standard Metric Ø134x2.5 / Ø135x2.5 / Ø133x2.5 mm (24% squeeze, 76% fill), AS568-159 (27.5%), or printed TPU!
    const xzPlane = plane(vector(0, 0, 0) * millimeter, vector(0, -1, 0), vector(1, 0, 0));
    const zAxis   = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));
    var skGland = newSketchOnPlane(context, id + "skGland", { "sketchPlane" : xzPlane });
    skPolyline(skGland, "gl", {
        "points" : [
            vector(rSpigotOut,                    zRimSeat - 0.50 * millimeter),
            vector(70.50 * millimeter,            zRimSeat - 0.50 * millimeter),
            vector(70.50 * millimeter,            zRimSeat),
            vector(70.15 * millimeter,            zRimSeat + 0.35 * millimeter),
            vector(70.15 * millimeter,            zRimSeat + 1.90 * millimeter),
            vector(rSpigotOut,                    zRimSeat + 1.90 * millimeter),
            vector(rSpigotOut,                    zRimSeat - 0.50 * millimeter)
        ]
    });
    skSolve(skGland);
    opRevolve(context, id + "revGland", {
        "entities" : qSketchRegion(id + "skGland"),
        "axis" : zAxis,
        "angleForward" : 360 * degree
    });
    opDeleteBodies(context, id + "delSkGland", { "entities" : qCreatedBy(id + "skGland", EntityType.BODY) });
    cuts = append(cuts, qCreatedBy(id + "revGland", EntityType.BODY));

    return doSubtract(context, id + "final", solidWithHinge, cuts);
}

/*
 * Part 02A & 02B: 02A_Torre_Poleia_IMU_Corpo & 02B_Torre_Poleia_IMU_Tubo
 *   - 02A_Torre_Poleia_IMU_Corpo: Print UPRIGHT with Z = 100 mm flat on bed — 0% supports!
 *     Integrates pulley clevis (Ø30 pulley axle at X=-13, Z=130), stepped 45-deg captive tube socket at (0,0),
 *     and elevated GY-BNO055 IMU platform at Z_local=154.5 mm.
 *   - 02B_Torre_Poleia_IMU_Tubo: Print UPSIDE-DOWN with Z = 115 mm flat on bed — 0% supports!
 *     Captive central rope-guide tube w/ 45-deg collar locked between 01_Well_Lid_Base and 02A_Torre_Poleia_IMU_Corpo.
 */
function buildPulleyImuTower(context is Context, id is Id,
                             zTopDeck is ValueWithUnits, towerBolts is array,
                             useChamuca is boolean,
                             imuCx is ValueWithUnits, imuFloor is ValueWithUnits,
                             imuLen is ValueWithUnits, imuWid is ValueWithUnits,
                             flipImuOpening is boolean) returns map
{
    const zSlotLow  = 141.5 * millimeter; // Rope entry/exit arch base (clears winch rope & pulley flanks!)
    const zBridgeBot = 145.5 * millimeter; // Central pulley dome arch base (rises to 151.8 mm apex, 0% supports!)
    const rimH = 2.5 * millimeter;         // 2.5 mm tall IMU containment rim
    const rimW = 1.8 * millimeter;

    const rTubeOut    = 4.50 * millimeter; // Ø 9.00 mm OD spigot & barrel (mates into Ø 9.40 mm Base recess)
    const rTubeFlange = 6.20 * millimeter; // Ø 12.40 mm captive retention collar inside basePlate
    const hFlangeFlat = 1.80 * millimeter; // Cylindrical collar height Z = 100.00..101.80 mm
    const tubeRadClr  = 0.15 * millimeter; // Snug slip-fit radial clearance to 02A socket
    const tubeAxClr   = 0.15 * millimeter; // Axial clearance above collar so 02A clamps flat at Z = 100 mm

    // 1. Flanged base sitting flat on 01_Well_Lid_Base top deck (Z = 100..104 mm)
    var basePlate = makeRoundedBoxZ(context, id + "base",
        -35.5 * millimeter, 9.5 * millimeter,
        -22.0 * millimeter, 22.0 * millimeter,
        zTopDeck, zTopDeck + 4.0 * millimeter, 5.0 * millimeter);

    // 3. Fully-enclosed +X splash-shield pulley tower body (X = -30.5..+6.5 mm, Y = -12..+12 mm: closes +X rope & pulley spray!)
    //    Leaves all 4x M3 base bolts at (-29, +/-15.5) and (+4.5, +/-17.0) 100% accessible outside Y = +/-12.0 mm!
    const xTowerMin   = -30.5 * millimeter;
    const xTowerMax   =   6.5 * millimeter;
    const clevisHalfY =  12.0 * millimeter;
    const zCrownBot   = imuFloor - 5.0 * millimeter; // 149.5 mm
    const zCrownTop   = imuFloor - 0.8 * millimeter; // 153.7 mm (4.2 mm height for 3.5 mm Y-flare = 39.8 deg -> 0% supports!)

    var towerBody = makeRoundedBoxZ(context, id + "body",
        xTowerMin, xTowerMax,
        -clevisHalfY, clevisHalfY,
        zTopDeck, zCrownBot + 0.2 * millimeter, 2.0 * millimeter);

    // 3B. Smooth R=2.0 mm lofted crown transitioning to 90-deg rotated IMU deck (24 x 31 mm) + vertical top collar
    const rimHalfX   = imuWid / 2 + rimW;               // 8.5 mm (short side along X)
    const rimHalfY   = imuLen / 2 + rimW;               // 12.5 mm (long side along Y)
    const crownHalfX = rimHalfX + 3.5 * millimeter;     // 12.0 mm -> 24.0 mm along X
    const crownHalfY = rimHalfY + 3.0 * millimeter;     // 15.5 mm -> 31.0 mm along Y

    var skLoftBot = newSketchOnPlane(context, id + "skLoftBot", {
        "sketchPlane" : plane(vector(0 * millimeter, 0 * millimeter, zCrownBot), vector(0, 0, 1), vector(1, 0, 0))
    });
    sketchRoundedRect(skLoftBot, xTowerMin, xTowerMax, -clevisHalfY, clevisHalfY, 2.0 * millimeter);
    skSolve(skLoftBot);

    var skLoftTop = newSketchOnPlane(context, id + "skLoftTop", {
        "sketchPlane" : plane(vector(0 * millimeter, 0 * millimeter, zCrownTop), vector(0, 0, 1), vector(1, 0, 0))
    });
    sketchRoundedRect(skLoftTop, imuCx - crownHalfX, imuCx + crownHalfX, -crownHalfY, crownHalfY, 2.0 * millimeter);
    skSolve(skLoftTop);

    opLoft(context, id + "crownLoft", {
        "profileSubqueries" : [qSketchRegion(id + "skLoftBot"), qSketchRegion(id + "skLoftTop")],
        "bodyType" : ToolBodyType.SOLID
    });
    opDeleteBodies(context, id + "delSkLoft", {
        "entities" : qUnion([qCreatedBy(id + "skLoftBot", EntityType.BODY), qCreatedBy(id + "skLoftTop", EntityType.BODY)])
    });

    var crownCollar = makeRoundedBoxZ(context, id + "crownCollar",
        imuCx - crownHalfX, imuCx + crownHalfX,
        -crownHalfY, crownHalfY,
        zCrownTop - 0.2 * millimeter, imuFloor, 2.0 * millimeter);

    // 4. Elevated 90-deg rotated IMU containment rim (imuWid along X, imuLen along Y)
    var imuRim = makeRoundedBoxZ(context, id + "imuRim",
        imuCx - rimHalfX, imuCx + rimHalfX,
        -rimHalfY, rimHalfY,
        imuFloor - 0.5 * millimeter, imuFloor + rimH, 1.2 * millimeter);

    var addParts = [
        basePlate,
        towerBody,
        qCreatedBy(id + "crownLoft", EntityType.BODY),
        crownCollar,
        imuRim
    ];

    // 5. 45-deg self-supporting coaxial bearing bosses on +/-Y cheeks (Y = +/-14.40 mm) to house full 8.2 mm Chamuca barrel!
    if (useChamuca)
    {
        const yBossOut = max(clevisHalfY + 0.5 * millimeter, 14.40 * millimeter);
        const yBossIn  = clevisHalfY - 0.5 * millimeter;
        const dyBoss   = yBossOut - yBossIn;
        const rTip     = 8.0 * millimeter;
        const rBase    = rTip + dyBoss; // Exact 45.0-deg slope -> <=45 deg overhang everywhere when printed upright!

        fCone(context, id + "bossN", {
            "bottomCenter" : vector(-13.0 * millimeter, -yBossIn,  130.0 * millimeter),
            "topCenter"    : vector(-13.0 * millimeter, -yBossOut, 130.0 * millimeter),
            "bottomRadius" : rBase,
            "topRadius"    : rTip
        });
        fCone(context, id + "bossP", {
            "bottomCenter" : vector(-13.0 * millimeter,  yBossIn,  130.0 * millimeter),
            "topCenter"    : vector(-13.0 * millimeter,  yBossOut, 130.0 * millimeter),
            "bottomRadius" : rBase,
            "topRadius"    : rTip
        });
        addParts = append(addParts, qCreatedBy(id + "bossN", EntityType.BODY));
        addParts = append(addParts, qCreatedBy(id + "bossP", EntityType.BODY));
    }

    var solid = doUnion(context, id + "u", addParts);

    var cuts = [];

    // 1. Pulley internal slot: open ONLY on -X (toward winch + water tray!), 100% CLOSED on +X (2.9 mm solid splash wall X=3.6..6.5!)
    //    Below Z = 115.0 mm, X = [-6.5..+6.5] remains solid around the Ø 9.30 mm tube socket (1.85 mm symmetric -X/+X wall!).
    fCuboid(context, id + "pulleySlotBack", {
        "corner1" : vector(-32.0 * millimeter, -6.7 * millimeter, zTopDeck + 4.0 * millimeter),
        "corner2" : vector( -6.5 * millimeter,  6.7 * millimeter, zSlotLow)
    });
    cuts = append(cuts, qCreatedBy(id + "pulleySlotBack", EntityType.BODY));

    fCuboid(context, id + "pulleySlotFront", {
        "corner1" : vector(-7.5 * millimeter, -6.7 * millimeter, zTopDeck + 15.0 * millimeter),
        "corner2" : vector( 3.6 * millimeter,  6.7 * millimeter, zSlotLow)
    });
    cuts = append(cuts, qCreatedBy(id + "pulleySlotFront", EntityType.BODY));

    fCuboid(context, id + "pulleyWheelDome", {
        "corner1" : vector(-24.0 * millimeter, -6.7 * millimeter, zSlotLow - 1.0 * millimeter),
        "corner2" : vector( -0.5 * millimeter,  6.7 * millimeter, zBridgeBot)
    });
    cuts = append(cuts, qCreatedBy(id + "pulleyWheelDome", EntityType.BODY));

    // Teardrop roof over internal chamber (X = -32.0..+3.6 mm -> stops inside 2.9 mm solid +X splash wall, 0% supports!)
    const tdLowPl = plane(vector(-32.0 * millimeter, 0 * millimeter, 0 * millimeter), vector(1, 0, 0), vector(0, 1, 0));
    var skTdLow = newSketchOnPlane(context, id + "skTdLow", { "sketchPlane" : tdLowPl });
    skLineSegment(skTdLow, "tdL",  { "start" : vector(-6.7 * millimeter, zSlotLow - 0.5 * millimeter), "end" : vector(-6.7 * millimeter, zSlotLow) });
    skArc(skTdLow, "tdArcL",       { "start" : vector(-6.7 * millimeter, zSlotLow), "mid" : vector(-4.2 * millimeter, zSlotLow + 3.7 * millimeter), "end" : vector(0.0 * millimeter, zSlotLow + 6.3 * millimeter) });
    skArc(skTdLow, "tdArcR",       { "start" : vector(0.0 * millimeter, zSlotLow + 6.3 * millimeter), "mid" : vector(4.2 * millimeter, zSlotLow + 3.7 * millimeter), "end" : vector(6.7 * millimeter, zSlotLow) });
    skLineSegment(skTdLow, "tdR",  { "start" : vector(6.7 * millimeter, zSlotLow), "end" : vector(6.7 * millimeter, zSlotLow - 0.5 * millimeter) });
    skLineSegment(skTdLow, "tdB",  { "start" : vector(6.7 * millimeter, zSlotLow - 0.5 * millimeter), "end" : vector(-6.7 * millimeter, zSlotLow - 0.5 * millimeter) });
    skSolve(skTdLow);
    opExtrude(context, id + "extTdLow", {
        "entities" : qSketchRegion(id + "skTdLow"),
        "direction" : vector(1, 0, 0),
        "endBound" : BoundingType.BLIND,
        "endDepth" : 35.6 * millimeter
    });
    opDeleteBodies(context, id + "delSkTdLow", { "entities" : qCreatedBy(id + "skTdLow", EntityType.BODY) });
    cuts = append(cuts, qCreatedBy(id + "extTdLow", EntityType.BODY));

    // Teardrop roof over central pulley wheel dome (X = -24.0..-0.5, Z = 145.5 -> 151.8 mm apex, >=2.9 mm wall to tapered crown!)
    const tdPlane = plane(vector(-24.0 * millimeter, 0 * millimeter, 0 * millimeter), vector(1, 0, 0), vector(0, 1, 0));
    var skTd = newSketchOnPlane(context, id + "skTd", { "sketchPlane" : tdPlane });
    skLineSegment(skTd, "tdL", {
        "start" : vector(-6.7 * millimeter, zBridgeBot - 0.5 * millimeter),
        "end"   : vector(-6.7 * millimeter, zBridgeBot)
    });
    skArc(skTd, "tdArcL", {
        "start" : vector(-6.7 * millimeter, zBridgeBot),
        "mid"   : vector(-4.2 * millimeter, 149.2 * millimeter),
        "end"   : vector(0.0 * millimeter, 151.8 * millimeter)
    });
    skArc(skTd, "tdArcR", {
        "start" : vector(0.0 * millimeter, 151.8 * millimeter),
        "mid"   : vector(4.2 * millimeter, 149.2 * millimeter),
        "end"   : vector(6.7 * millimeter, zBridgeBot)
    });
    skLineSegment(skTd, "tdR", {
        "start" : vector(6.7 * millimeter, zBridgeBot),
        "end"   : vector(6.7 * millimeter, zBridgeBot - 0.5 * millimeter)
    });
    skLineSegment(skTd, "tdB", {
        "start" : vector(6.7 * millimeter, zBridgeBot - 0.5 * millimeter),
        "end"   : vector(-6.7 * millimeter, zBridgeBot - 0.5 * millimeter)
    });
    skSolve(skTd);
    opExtrude(context, id + "extTd", {
        "entities" : qSketchRegion(id + "skTd"),
        "direction" : vector(1, 0, 0),
        "endBound" : BoundingType.BLIND,
        "endDepth" : 23.5 * millimeter
    });
    opDeleteBodies(context, id + "delSkTd", { "entities" : qCreatedBy(id + "skTd", EntityType.BODY) });
    cuts = append(cuts, qCreatedBy(id + "extTd", EntityType.BODY));

    // 2. Pulley axle / Chamuca bushing bores along Y at X = -13.0, Z = 130.0 mm
    //    With Chamucas: Ø 6.20 mm barrel through-bore + inner Ø 9.40 mm flange counterbores (|Y| = 6.05..8.25 mm)
    //    Without Chamucas: Ø 4.30 mm shaft bore
    fCylinder(context, id + "axleBore", {
        "bottomCenter" : vector(-13.0 * millimeter, -20.0 * millimeter, 130.0 * millimeter),
        "topCenter"    : vector(-13.0 * millimeter,  20.0 * millimeter, 130.0 * millimeter),
        "radius"       : useChamuca ? (3.10 * millimeter) : (2.15 * millimeter)
    });
    cuts = append(cuts, qCreatedBy(id + "axleBore", EntityType.BODY));

    if (useChamuca)
    {
        fCylinder(context, id + "chCbN", {
            "bottomCenter" : vector(-13.0 * millimeter, -8.25 * millimeter, 130.0 * millimeter),
            "topCenter"    : vector(-13.0 * millimeter, -6.00 * millimeter, 130.0 * millimeter),
            "radius"       : 4.70 * millimeter
        });
        fCylinder(context, id + "chCbP", {
            "bottomCenter" : vector(-13.0 * millimeter,  6.00 * millimeter, 130.0 * millimeter),
            "topCenter"    : vector(-13.0 * millimeter,  8.25 * millimeter, 130.0 * millimeter),
            "radius"       : 4.70 * millimeter
        });
        cuts = append(cuts, qCreatedBy(id + "chCbN", EntityType.BODY));
        cuts = append(cuts, qCreatedBy(id + "chCbP", EntityType.BODY));
    }

    // 3. Stepped 45-deg self-supporting socket at (0, 0) for captive 02B_Torre_Poleia_IMU_Tubo
    const rSockFlange  = rTubeFlange + tubeRadClr; // 6.35 mm -> Ø 12.70 mm collar recess
    const rSockBarrel  = rTubeOut + tubeRadClr;    // 4.65 mm -> Ø 9.30 mm upper tube bore
    const zSockStep    = zTopDeck + hFlangeFlat + tubeAxClr; // 101.95 mm
    const zSockConeTop = zSockStep + (rSockFlange - rSockBarrel); // 103.65 mm (45.0-deg slope inside basePlate)

    fCylinder(context, id + "tubeSockFlange", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zTopDeck - 1.0 * millimeter),
        "topCenter"    : vector(0 * millimeter, 0 * millimeter, zSockStep),
        "radius"       : rSockFlange
    });
    fCone(context, id + "tubeSockCone", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zSockStep),
        "topCenter"    : vector(0 * millimeter, 0 * millimeter, zSockConeTop),
        "bottomRadius" : rSockFlange,
        "topRadius"    : rSockBarrel
    });
    fCylinder(context, id + "tubeSockBarrel", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zSockConeTop),
        "topCenter"    : vector(0 * millimeter, 0 * millimeter, zTopDeck + 16.0 * millimeter),
        "radius"       : rSockBarrel
    });
    var tubeSocket = doUnion(context, id + "tubeSockU", [
        qCreatedBy(id + "tubeSockFlange", EntityType.BODY),
        qCreatedBy(id + "tubeSockCone",   EntityType.BODY),
        qCreatedBy(id + "tubeSockBarrel", EntityType.BODY)
    ]);
    cuts = append(cuts, tubeSocket);

    // 4. 4x M3 mounting bolt holes in base plate
    for (var i = 0; i < 4; i += 1)
    {
        fCylinder(context, id + ("mb" ~ i), {
            "bottomCenter" : vector(towerBolts[i][0], towerBolts[i][1], zTopDeck - 1.0 * millimeter),
            "topCenter" : vector(towerBolts[i][0], towerBolts[i][1], zTopDeck + 6.0 * millimeter),
            "radius" : 1.7 * millimeter
        });
        cuts = append(cuts, qCreatedBy(id + ("mb" ~ i), EntityType.BODY));
    }

    // 5. 90-deg Rotated GY-BNO055 PCB alignment pocket (13.4 mm along X x 21.4 mm along Y) + +X (or -X) cable exit notch
    cuts = append(cuts, makeRoundedBoxZ(context, id + "imuPocket",
        imuCx - imuWid / 2, imuCx + imuWid / 2,
        -imuLen / 2, imuLen / 2,
        imuFloor, imuFloor + rimH + 2.0 * millimeter, 0.5 * millimeter));

    const notchXMin = flipImuOpening ? (imuCx - crownHalfX - 2.0 * millimeter) : (imuCx + imuWid / 2 - 1.0 * millimeter);
    const notchXMax = flipImuOpening ? (imuCx - imuWid / 2 + 1.0 * millimeter) : (imuCx + crownHalfX + 2.0 * millimeter);
    fCuboid(context, id + "imuWireNotch", {
        "corner1" : vector(notchXMin, -7.0 * millimeter, imuFloor),
        "corner2" : vector(notchXMax,  7.0 * millimeter, imuFloor + rimH + 2.0 * millimeter)
    });
    cuts = append(cuts, qCreatedBy(id + "imuWireNotch", EntityType.BODY));

    var corpo = doSubtract(context, id + "final", solid, cuts);
    var tubo  = buildRopeGuideTube(context, id + "tube", zTopDeck, rTubeOut, rTubeFlange, hFlangeFlat);

    return { "body" : corpo, "tube" : tubo };
}

/*
 * Part 02B: 02B_Torre_Poleia_IMU_Tubo (Print UPSIDE-DOWN with Z = 115.0 mm flat on bed — 0% supports!)
 * Captive central rope-guide tube seated between 01_Well_Lid_Base (Z = 98.15..100.0 mm)
 * and 02A_Torre_Poleia_IMU_Corpo 45-deg stepped collar (Z = 100.0..103.5 mm), rising to Z = 115.0 mm.
 */
function buildRopeGuideTube(context is Context, id is Id,
                            zTopDeck is ValueWithUnits,
                            rTubeOut is ValueWithUnits, rTubeFlange is ValueWithUnits,
                            hFlangeFlat is ValueWithUnits) returns Query
{
    const hFlangeCone = rTubeFlange - rTubeOut;          // 1.70 mm -> exact 45.0-deg self-supporting collar taper
    const zTubeBot    = zTopDeck - 1.85 * millimeter;    // 98.15 mm (0.15 mm bottom clearance in 98.00 mm Base recess)
    const zTubeTop    = zTopDeck + 15.00 * millimeter;   // 115.00 mm (flat build-plate face when printed upside-down!)
    const rBore       = 1.80 * millimeter;               // Ø 3.60 mm central rope bore
    const rFunnel     = 3.15 * millimeter;               // Ø 6.30 mm entry/exit anti-chafe funnel mouths
    const hFunnel     = 2.50 * millimeter;               // 28.4-deg funnel taper (0% supports)
    const spigotBevel = 0.30 * millimeter;               // 45-deg bottom outer lead-in bevel

    const xzPlane = plane(vector(0, 0, 0) * millimeter, vector(0, -1, 0), vector(1, 0, 0));
    const zAxis   = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));

    var sk = newSketchOnPlane(context, id + "skTube", { "sketchPlane" : xzPlane });
    skPolyline(sk, "prof", {
        "points" : [
            vector(rFunnel,                 zTubeBot),
            vector(rTubeOut - spigotBevel,  zTubeBot),
            vector(rTubeOut,                zTubeBot + spigotBevel),
            vector(rTubeOut,                zTopDeck),
            vector(rTubeFlange,             zTopDeck),
            vector(rTubeFlange,             zTopDeck + hFlangeFlat),
            vector(rTubeOut,                zTopDeck + hFlangeFlat + hFlangeCone),
            vector(rTubeOut,                zTubeTop),
            vector(rFunnel,                 zTubeTop),
            vector(rBore,                   zTubeTop - hFunnel),
            vector(rBore,                   zTubeBot + hFunnel),
            vector(rFunnel,                 zTubeBot)
        ]
    });
    skSolve(sk);

    opRevolve(context, id + "revTube", {
        "entities" : qSketchRegion(id + "skTube"),
        "axis" : zAxis,
        "angleForward" : 360 * degree
    });
    opDeleteBodies(context, id + "delSkTube", { "entities" : qCreatedBy(id + "skTube", EntityType.BODY) });
    return qCreatedBy(id + "revTube", EntityType.BODY);
}

/*
 * Part 03: 03_Poleia_Guincho (Print FLAT on side face Y = -5.85 mm — 100% 0% supports!)
 *   - Centered at (X = -13.0 mm, Y = 0.0 mm, Z = 130.0 mm) inside 02A_Torre_Poleia_IMU_Corpo clevis
 *   - Ø 30.0 mm OD x 11.70 mm width (Y = -5.85..+5.85 mm -> 0.20 mm/side clearance to Chamuca thrust flanges at +/-6.05 mm!)
 *   - Smooth R = 11.6..12.0 mm rounded rope bed + 45-deg self-supporting V-flanges (guides Ø 2 mm rope dead-center at X = 0.0 mm!)
 *   - With Chamucas (default): Ø 4.30 mm easy press-fit bore on Ø 4.2 mm shaft (shaft + pulley + Chamucas rotate together!)
 *   - Without Chamucas: Ø 5.00 mm free-running bore
 */
function buildWinchPulley(context is Context, id is Id, useChamuca is boolean) returns Query
{
    const pCenter = vector(-13.0 * millimeter, 0 * millimeter, 130.0 * millimeter);
    const pAxis   = line(pCenter, vector(0, 1, 0));
    const rBore   = useChamuca ? (2.15 * millimeter) : (2.50 * millimeter);
    const rChamf  = rBore + 0.35 * millimeter;
    // Sketch plane: normal = (0, 0, -1), x = (1, 0, 0) -> y = normal x x = (0, +1, 0) => (u, v) = (R, Y)
    const skPlane = plane(pCenter, vector(0, 0, -1), vector(1, 0, 0));

    var sk = newSketchOnPlane(context, id + "skPulley", { "sketchPlane" : skPlane });
    skLineSegment(sk, "p1",  { "start" : vector(rChamf,            -5.85 * millimeter), "end" : vector(14.50 * millimeter, -5.85 * millimeter) });
    skLineSegment(sk, "p2",  { "start" : vector(14.50 * millimeter, -5.85 * millimeter), "end" : vector(15.00 * millimeter, -5.35 * millimeter) });
    skLineSegment(sk, "p3",  { "start" : vector(15.00 * millimeter, -5.35 * millimeter), "end" : vector(15.00 * millimeter, -4.35 * millimeter) });
    skLineSegment(sk, "p4",  { "start" : vector(15.00 * millimeter, -4.35 * millimeter), "end" : vector(12.00 * millimeter, -1.35 * millimeter) });
    skArc(sk, "pBed",        { "start" : vector(12.00 * millimeter, -1.35 * millimeter), "mid" : vector(11.60 * millimeter,  0.00 * millimeter), "end" : vector(12.00 * millimeter,  1.35 * millimeter) });
    skLineSegment(sk, "p5",  { "start" : vector(12.00 * millimeter,  1.35 * millimeter), "end" : vector(15.00 * millimeter,  4.35 * millimeter) });
    skLineSegment(sk, "p6",  { "start" : vector(15.00 * millimeter,  4.35 * millimeter), "end" : vector(15.00 * millimeter,  5.35 * millimeter) });
    skLineSegment(sk, "p7",  { "start" : vector(15.00 * millimeter,  5.35 * millimeter), "end" : vector(14.50 * millimeter,  5.85 * millimeter) });
    skLineSegment(sk, "p8",  { "start" : vector(14.50 * millimeter,  5.85 * millimeter), "end" : vector(rChamf,             5.85 * millimeter) });
    skLineSegment(sk, "p9",  { "start" : vector(rChamf,             5.85 * millimeter), "end" : vector(rBore,              5.50 * millimeter) });
    skLineSegment(sk, "p10", { "start" : vector(rBore,              5.50 * millimeter), "end" : vector(rBore,             -5.50 * millimeter) });
    skLineSegment(sk, "p11", { "start" : vector(rBore,             -5.50 * millimeter), "end" : vector(rChamf,            -5.85 * millimeter) });
    skSolve(sk);

    opRevolve(context, id + "revPulley", {
        "entities" : qSketchRegion(id + "skPulley"),
        "axis" : pAxis,
        "angleForward" : 360 * degree
    });
    opDeleteBodies(context, id + "delSkPulley", { "entities" : qCreatedBy(id + "skPulley", EntityType.BODY) });
    return qCreatedBy(id + "revPulley", EntityType.BODY);
}

/*
 * Part 03B & 03C: 03B_Chamuca_Poleia_Esq & 03C_Chamuca_Poleia_Dir — Live-Derived from Original "Base plate"
 *   (Ø 9.0x2.2 mm flange INSIDE at |Y| = 6.05..8.25 mm + Ø 6.0x6.0 mm barrel OUTWARD to |Y| = 14.25 mm + Ø 4.2 mm bore)
 */
function buildPulleyChamucas(context is Context, id is Id) returns map
{
    const xAxis = line(vector(0, 0, 0) * millimeter, vector(1, 0, 0));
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

    opPattern(context, id + "copyR", {
        "entities" : chL,
        "transforms" : [identityTransform()],
        "instanceNames" : ["chR"]
    });
    var chR = qCreatedBy(id + "copyR", EntityType.BODY);

    // Left (-Y) bushing: flange INSIDE at Y = -6.05..-8.25, barrel OUTWARD at Y = -8.25..-14.25
    opTransform(context, id + "placeL", {
        "bodies" : chL,
        "transform" : transform(vector(-13.0 * millimeter, -6.05 * millimeter, 130.0 * millimeter)) * rotationAround(xAxis, 90.0 * degree) * transform(vector(-cxL, -cyL, -z0L))
    });

    // Right (+Y) bushing: flange INSIDE at Y = +6.05..+8.25, barrel OUTWARD at Y = +8.25..+14.25
    opTransform(context, id + "placeR", {
        "bodies" : chR,
        "transform" : transform(vector(-13.0 * millimeter, 6.05 * millimeter, 130.0 * millimeter)) * rotationAround(xAxis, -90.0 * degree) * transform(vector(-cxL, -cyL, -z0L))
    });

    return { "left" : chL, "right" : chR };
}

/*
 * Part 04: 04_Tampa_IMU (Print UPSIDE-DOWN with Z = 164.0 mm flat on bed — 0% supports)
 * 90-deg Rotated snap-on splash cover over elevated GY-BNO055 cradle (imuWid along X, imuLen along Y).
 */
function buildImuCover(context is Context, id is Id,
                       imuCx is ValueWithUnits, imuFloor is ValueWithUnits,
                       imuLen is ValueWithUnits, imuWid is ValueWithUnits,
                       flipImuOpening is boolean) returns Query
{
    const rimW = 1.8 * millimeter;
    const snapClr = 0.15 * millimeter;
    const rimHalfX   = imuWid / 2 + rimW;
    const rimHalfY   = imuLen / 2 + rimW;
    const crownHalfX = rimHalfX + 3.5 * millimeter;
    const crownHalfY = rimHalfY + 3.0 * millimeter;
    const cavHalfX   = rimHalfX + snapClr;
    const cavHalfY   = rimHalfY + snapClr;
    const zCapTop    = imuFloor + 9.5 * millimeter;

    var outer = makeRoundedBoxZ(context, id + "outer",
        imuCx - crownHalfX, imuCx + crownHalfX,
        -crownHalfY, crownHalfY,
        imuFloor, zCapTop, 2.0 * millimeter);

    var cav = makeRoundedBoxZ(context, id + "cav",
        imuCx - cavHalfX, imuCx + cavHalfX,
        -cavHalfY, cavHalfY,
        imuFloor - 1.0 * millimeter, zCapTop - 2.0 * millimeter, 1.0 * millimeter);

    // Side cable exit notch on +X edge (or -X if flipped), matching 02A_Torre_Poleia_IMU_Corpo
    const slotXMin = flipImuOpening ? (imuCx - crownHalfX - 2.0 * millimeter) : (imuCx + cavHalfX - 1.0 * millimeter);
    const slotXMax = flipImuOpening ? (imuCx - cavHalfX + 1.0 * millimeter) : (imuCx + crownHalfX + 2.0 * millimeter);
    fCuboid(context, id + "wireSlot", {
        "corner1" : vector(slotXMin, -7.0 * millimeter, imuFloor - 1.0 * millimeter),
        "corner2" : vector(slotXMax,  7.0 * millimeter, imuFloor + 4.0 * millimeter)
    });

    return doSubtract(context, id + "final", outer, [cav, qCreatedBy(id + "wireSlot", EntityType.BODY)]);
}

/*
 * Part 05: 05_Batente_Ancora (Print UPSIDE-DOWN on flat Z = 95.3 mm top face — 0% supports!)
 * Anchor haul cut-off pivot arm:
 *   - Ø28 OD / Ø19 ID stop ring centered at (0, 0) around anchor rope (Z = 89.5..95.3 mm, 5.8 mm thick)
 *   - 6.0 x 8.8 mm lever beam (Z = 86.5..95.3 mm) w/ Ø5.0 mm inner pivot bore on Ø4.2 mm shaft at (X = 56.0, Z = 91.0)
 *   - Integrated downward actuator nose at X = 69.5..77.5 mm reaching Z = 84.0 mm at 0 deg (presses
 *     standard V-15/KW3 microswitch plunger from Z = 86.0 mm free down 2.0 mm past the 84.5 mm click point!)
 *   - At -18 deg rest (anchor out), ring hangs down and nose lifts clear of switch
 *   - Vertical Ø2.8 mm M3 bore allows optional M3 screw fine-tuning.
 */
function buildAnchorStopArm(context is Context, id is Id,
                            hingeX is ValueWithUnits, hingeZ is ValueWithUnits,
                            armTilt is ValueWithUnits) returns Query
{
    const zTop     = hingeZ + 4.3 * millimeter; // 95.3 mm (100% FLAT top face — build plate upside-down, 1.8 mm wall over Ø5.0 bore!)
    const zArmBot  = hingeZ - 4.5 * millimeter; // 86.5 mm (8.8 mm tall beam -> 2.0 mm bottom wall under Ø5.0 bore)
    const zRingBot = 89.5 * millimeter;         // 89.5 mm fixed -> Z_world = 129.50 mm exact anchor stop underside!
    const zNoseBot = 84.0 * millimeter;         // Downward actuator pad -> presses switch plunger (86 -> 84 mm)
    const halfW    = 3.0 * millimeter;          // 6.0 mm wide (0.30 mm/side clearance in Base 6.6 mm slot)

    // 1. Anchor stop ring centered at (0, 0)
    fCylinder(context, id + "ringOut", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zRingBot),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, zTop),
        "radius" : 14.0 * millimeter
    });

    // 2. Main lever arm from ring through hinge to tip
    fCuboid(context, id + "arm", {
        "corner1" : vector(11.5 * millimeter, -halfW, zArmBot),
        "corner2" : vector(hingeX + 21.5 * millimeter, halfW, zTop)
    });

    // 3. Reinforced ring-to-arm neck (flush with Z=zTop build plate)
    fCuboid(context, id + "neck", {
        "corner1" : vector(10.0 * millimeter, -5.0 * millimeter, zRingBot),
        "corner2" : vector(16.0 * millimeter, 5.0 * millimeter, zTop)
    });

    // 4. Integrated downward microswitch actuator nose (0% overhang upside-down!)
    fCuboid(context, id + "nose", {
        "corner1" : vector(hingeX + 13.5 * millimeter, -halfW, zNoseBot),
        "corner2" : vector(hingeX + 21.5 * millimeter, halfW, zTop)
    });

    var solid = doUnion(context, id + "u", [
        qCreatedBy(id + "ringOut", EntityType.BODY),
        qCreatedBy(id + "arm", EntityType.BODY),
        qCreatedBy(id + "neck", EntityType.BODY),
        qCreatedBy(id + "nose", EntityType.BODY)
    ]);

    // Cutouts: Ø19 mm anchor bore + entry chamfer, Ø5.0 mm inner pivot bore (no bushings!), Ø2.8 mm M3 fine-tune bore
    fCylinder(context, id + "ringIn", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zRingBot - 1.0 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, zTop + 1.0 * millimeter),
        "radius" : 9.5 * millimeter
    });
    fCone(context, id + "ringLead", {
        "bottomCenter" : vector(0 * millimeter, 0 * millimeter, zRingBot - 0.5 * millimeter),
        "topCenter" : vector(0 * millimeter, 0 * millimeter, zRingBot + 1.5 * millimeter),
        "bottomRadius" : 11.2 * millimeter,
        "topRadius" : 9.5 * millimeter
    });
    fCylinder(context, id + "hingePin", {
        "bottomCenter" : vector(hingeX, -6.0 * millimeter, hingeZ),
        "topCenter" : vector(hingeX, 6.0 * millimeter, hingeZ),
        "radius" : 2.50 * millimeter
    });
    fCylinder(context, id + "actScrew", {
        "bottomCenter" : vector(hingeX + 17.4 * millimeter, 0 * millimeter, zNoseBot - 1.0 * millimeter),
        "topCenter" : vector(hingeX + 17.4 * millimeter, 0 * millimeter, zTop + 1.0 * millimeter),
        "radius" : 1.4 * millimeter
    });

    var armFinal = doSubtract(context, id + "final", solid, [
        qCreatedBy(id + "ringIn", EntityType.BODY),
        qCreatedBy(id + "ringLead", EntityType.BODY),
        qCreatedBy(id + "hingePin", EntityType.BODY),
        qCreatedBy(id + "actScrew", EntityType.BODY)
    ]);

    // Kinematic travel rotation around hinge axis (X=54, Z=91, axis=+Y):
    // Negative armTilt (e.g. -18 deg) drops ring DOWN into well and lifts outboard tip UP away from switch.
    // 0 deg (or +2 deg) is anchor pushed UP -> outboard actuator nose presses switch plunger DOWN!
    if (abs(armTilt) > 0.001 * degree)
    {
        const hingeAxis = line(vector(hingeX, 0 * millimeter, hingeZ), vector(0, 1, 0));
        opTransform(context, id + "rot", {
            "bodies" : armFinal,
            "transform" : rotationAround(hingeAxis, armTilt)
        });
    }

    return armFinal;
}

/*
 * Part 06 (Reference Only — DO NOT 3D PRINT): 06_Fim_Curso_Ref
 * Standard V-15 / KW3 / G5W11 waterproof microswitch mounted flush on +Y face (Y = -5.25 mm)
 * of 03_Suporte_Fim_Curso using its exact Ø3.0 mm holes at (68.0, 70.0) & (94.0, 80.0).
 *   - Body    : X = [64.5, 97.0] mm, Y = [-5.25, +5.05] mm (10.3 mm wide, centered on Y = -0.1 mm), Z = [67.0, 83.0] mm
 *   - Plunger : X = [69.4, 73.4] mm (centered X = 71.4 mm under actuator nose), Z = 83.0..86.0 mm (clicks at Z = 84.5 mm)
 *   - 3x spade terminals extending below Z = 67.0 mm
 */
function buildLimitSwitchRef(context is Context, id is Id, hingeX is ValueWithUnits) returns Query
{
    const dx = hingeX - 54.0 * millimeter; // +15.0 mm shift for Ø 134 mm well

    // Main switch housing (32.5 x 10.3 x 16.0 mm)
    fCuboid(context, id + "body", {
        "corner1" : vector(64.5 * millimeter + dx, -5.25 * millimeter, 67.0 * millimeter),
        "corner2" : vector(97.0 * millimeter + dx,  5.05 * millimeter, 83.0 * millimeter)
    });

    // Plunger button (free position top at Z = 86.0 mm; click / operating point = 84.5 mm)
    fCuboid(context, id + "plunger", {
        "corner1" : vector(69.4 * millimeter + dx, -1.9 * millimeter, 82.5 * millimeter),
        "corner2" : vector(73.4 * millimeter + dx,  1.7 * millimeter, 86.0 * millimeter)
    });

    // 3x bottom spade terminals (COM, NC, NO)
    fCuboid(context, id + "t1", {
        "corner1" : vector(67.5 * millimeter + dx, -2.5 * millimeter, 59.0 * millimeter),
        "corner2" : vector(68.5 * millimeter + dx,  2.3 * millimeter, 67.5 * millimeter)
    });
    fCuboid(context, id + "t2", {
        "corner1" : vector(80.5 * millimeter + dx, -2.5 * millimeter, 59.0 * millimeter),
        "corner2" : vector(81.5 * millimeter + dx,  2.3 * millimeter, 67.5 * millimeter)
    });
    fCuboid(context, id + "t3", {
        "corner1" : vector(93.5 * millimeter + dx, -2.5 * millimeter, 59.0 * millimeter),
        "corner2" : vector(94.5 * millimeter + dx,  2.3 * millimeter, 67.5 * millimeter)
    });

    var solid = doUnion(context, id + "u", [
        qCreatedBy(id + "body", EntityType.BODY),
        qCreatedBy(id + "plunger", EntityType.BODY),
        qCreatedBy(id + "t1", EntityType.BODY),
        qCreatedBy(id + "t2", EntityType.BODY),
        qCreatedBy(id + "t3", EntityType.BODY)
    ]);

    // Exact 2x Ø3.1 mm mounting through-holes aligned with 03_Suporte_Fim_Curso
    fCylinder(context, id + "m1", {
        "bottomCenter" : vector(68.0 * millimeter + dx, -6.5 * millimeter, 70.0 * millimeter),
        "topCenter" : vector(68.0 * millimeter + dx,  6.5 * millimeter, 70.0 * millimeter),
        "radius" : 1.55 * millimeter
    });
    fCylinder(context, id + "m2", {
        "bottomCenter" : vector(94.0 * millimeter + dx, -6.5 * millimeter, 80.0 * millimeter),
        "topCenter" : vector(94.0 * millimeter + dx,  6.5 * millimeter, 80.0 * millimeter),
        "radius" : 1.55 * millimeter
    });

    return doSubtract(context, id + "final", solid, [
        qCreatedBy(id + "m1", EntityType.BODY),
        qCreatedBy(id + "m2", EntityType.BODY)
    ]);
}

/*
 * Part 07: 07_Oring_Poco_134x2p5 — Standard Metric Ø 134.0 x 2.5 mm NBR/Silicone/EPDM O-Ring
 * (also compatible with Ø 135x2.5, Ø 133x2.5, AS568-159 133.02x2.62, or printed TPU 90A/95A!)
 * Seated flush against gland roof (Z_local = zRimSeat + 1.90 mm) so uncompressed bottom reaches
 * Z_local = zRimSeat - 0.60 mm (+0.60 mm / 24% axial compression against Z_world = 85.00 mm well rim).
 */
function buildWellOring(context is Context, id is Id,
                        zRimSeat is ValueWithUnits, rSpigotOut is ValueWithUnits) returns Query
{
    const xzPlane = plane(vector(0, 0, 0) * millimeter, vector(0, -1, 0), vector(1, 0, 0));
    const zAxis   = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));
    const csR     = 1.25 * millimeter;                       // Ø 2.50 mm cord cross-section
    const rMean   = max(67.0 * millimeter, rSpigotOut) + csR; // 68.25 mm (Ø 134.0 mm ID x Ø 139.0 mm OD)
    const zCenter = zRimSeat + 1.90 * millimeter - csR;      // zRimSeat + 0.65 mm (top at +1.90, bottom at -0.60)

    var sk = newSketchOnPlane(context, id + "skOring", { "sketchPlane" : xzPlane });
    skCircle(sk, "c", {
        "center" : vector(rMean, zCenter),
        "radius" : csR
    });
    skSolve(sk);
    opRevolve(context, id + "revOring", {
        "entities" : qSketchRegion(id + "skOring"),
        "axis" : zAxis,
        "angleForward" : 360 * degree
    });
    opDeleteBodies(context, id + "delSkOring", { "entities" : qCreatedBy(id + "skOring", EntityType.BODY) });
    return qCreatedBy(id + "revOring", EntityType.BODY);
}
