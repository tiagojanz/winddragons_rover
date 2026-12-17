FeatureScript 3112;
import(path : "onshape/std/common.fs", version : "3112.0");
TC::import(path : "6b640a407d78066bd5e41c7a/845d049782179b9faee8b6e6/c953720c264ce001f1a82dc1", version : "b3ae84cf8f7b4c6a59cdc7d5");

/*
 * WindDragons Rover — Standalone Top-Adjustable Rudder/Thruster Shaft Retrofit Kit
 *
 * Designed specifically as a drop-in retrofit for a fiberglass-repaired 04_Quadrante_Motor
 * pocket without altering WindDragons_Buoy_Quadrants_V2.fs or existing V2 parts.
 *
 * Compensates -11.0 mm to +6.0 mm (17 mm total) of bottom pocket height error via a top-accessible
 * M22 x 2.5 mm threaded + asymmetric double-D keyed shaft, a sliding drive coupler engaging the
 * existing 05_Engrenagem_26T_V2 clutch slots, a fluted tension nut, and a hex jam locknut.
 *
 * 100% Support-Free & Bambu Lab X1 Carbon Printable Parts:
 *   01_Camisa_Roscada_Motor   : Print UPRIGHT on Z = 0 (0% supports)
 *   02_Acoplador_Deslizante_26T : Print UPSIDE-DOWN flat on top face Z = 111.0 mm (0% supports)
 *   03_Porca_Afinacao_M22     : Print FLAT on Z = 111.0 mm (0% supports)
 *   04_ContraPorca_M22        : Print FLAT on Z = 121.0 mm (0% supports)
 *   05_Anilha_Encosto_Fundo   : Optional smooth thrust washer, print FLAT (0% supports)
 */

export const BERCO_OD_BOUNDS      = { (millimeter) : [52.0, 56.0, 58.0] } as LengthBoundSpec;
export const SLEEVE_OD_BOUNDS     = { (millimeter) : [22.4, 23.0, 23.3] } as LengthBoundSpec;
export const TUBE_BORE_BOUNDS     = { (millimeter) : [9.8, 10.2, 11.0] } as LengthBoundSpec;
export const THREAD_CLR_BOUNDS    = { (millimeter) : [0.15, 0.25, 0.45] } as LengthBoundSpec;
export const COUPLER_CLR_BOUNDS   = { (millimeter) : [0.05, 0.15, 0.35] } as LengthBoundSpec;
export const FIBER_DROP_BOUNDS    = { (millimeter) : [-6.0, 0.0, 11.0] } as LengthBoundSpec;

annotation { "Feature Type Name" : "WindDragons Adjustable Rudder Shaft" }
export const windDragonsAdjustableRudderShaft = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Bottom Hub OD (clears fiberglass in 60mm pocket)" }
        isLength(definition.bercoOD, BERCO_OD_BOUNDS);

        annotation { "Name" : "Standpipe Sleeve OD (fits 23.6mm bore)" }
        isLength(definition.sleeveOD, SLEEVE_OD_BOUNDS);

        annotation { "Name" : "Carbon Tube Socket Bore" }
        isLength(definition.tubeBoreDia, TUBE_BORE_BOUNDS);

        annotation { "Name" : "M22x2.5 Thread Radial Clearance" }
        isLength(definition.threadRadialClr, THREAD_CLR_BOUNDS);

        annotation { "Name" : "Sliding Key & Tang Clearance" }
        isLength(definition.couplerClr, COUPLER_CLR_BOUNDS);

        annotation { "Name" : "Simulated Fiberglass Drop (assembly preview)" }
        isLength(definition.fiberglassDropSim, FIBER_DROP_BOUNDS);

        annotation { "Name" : "Include Bottom Thrust Washer", "Default" : true }
        definition.includeThrustWasher is boolean;

        annotation { "Name" : "Show Reference 26T Clutch & Standpipe", "Default" : true }
        definition.showReferenceGear is boolean;

        annotation { "Name" : "Print Layout (flat on Z=0 bed)", "Default" : false }
        definition.printLayout is boolean;
    }
    {
        const maleMajorD   = 22.0 * millimeter;
        const threadPitch  = 2.5 * millimeter;
        const femaleMajorD = maleMajorD + 2 * definition.threadRadialClr;

        // Asymmetric poka-yoke double-D flat limits (0.70 mm offset prevents 180 deg reversal)
        const flatXMin = -8.70 * millimeter;
        const flatXMax =  8.00 * millimeter;

        // 1. 01_Camisa_Roscada_Motor
        var sleeve = buildThreadedSleeve(context, id + "sleeve",
            definition.bercoOD, definition.sleeveOD, definition.tubeBoreDia,
            maleMajorD, threadPitch, flatXMin, flatXMax);

        if (!definition.printLayout && abs(definition.fiberglassDropSim) > 0.001 * millimeter)
        {
            opTransform(context, id + "dropSleeve", {
                "bodies" : sleeve,
                "transform" : transform(vector(0 * millimeter, 0 * millimeter, -definition.fiberglassDropSim))
            });
        }
        nameAndColor(context, sleeve, "01_Camisa_Roscada_Motor", color(0.14, 0.45, 0.72));

        // 2. 02_Acoplador_Deslizante_26T
        var coupler = buildSlidingCoupler(context, id + "coupler",
            maleMajorD, definition.couplerClr, flatXMin, flatXMax);
        if (definition.printLayout)
        {
            const rotX180 = rotationAround(line(vector(0, 0, 0) * millimeter, vector(1, 0, 0)), 180 * degree);
            opTransform(context, id + "placeCouplerPrint", {
                "bodies" : coupler,
                "transform" : transform(vector(60.0 * millimeter, 0 * millimeter, 111.0 * millimeter)) * rotX180
            });
        }
        nameAndColor(context, coupler, "02_Acoplador_Deslizante_26T", color(0.95, 0.48, 0.12));

        // 3. 03_Porca_Afinacao_M22
        var tensionNut = buildTensionNut(context, id + "tensionNut", femaleMajorD, threadPitch);
        if (definition.printLayout)
        {
            opTransform(context, id + "placeTensionNutPrint", {
                "bodies" : tensionNut,
                "transform" : transform(vector(110.0 * millimeter, 0 * millimeter, -111.0 * millimeter))
            });
        }
        nameAndColor(context, tensionNut, "03_Porca_Afinacao_M22", color(0.18, 0.64, 0.36));

        // 4. 04_ContraPorca_M22
        var jamNut = buildJamNut(context, id + "jamNut", femaleMajorD, threadPitch);
        if (definition.printLayout)
        {
            opTransform(context, id + "placeJamNutPrint", {
                "bodies" : jamNut,
                "transform" : transform(vector(156.0 * millimeter, 0 * millimeter, -121.0 * millimeter))
            });
        }
        nameAndColor(context, jamNut, "04_ContraPorca_M22", color(0.85, 0.24, 0.20));

        // 5. 05_Anilha_Encosto_Fundo (Optional smooth sacrificial thrust washer)
        if (definition.includeThrustWasher)
        {
            var washer = buildThrustWasher(context, id + "washer");
            if (definition.printLayout)
            {
                opTransform(context, id + "placeWasherPrint", {
                    "bodies" : washer,
                    "transform" : transform(vector(110.0 * millimeter, 48.0 * millimeter, -19.0 * millimeter))
                });
            }
            nameAndColor(context, washer, "05_Anilha_Encosto_Fundo", color(0.90, 0.78, 0.18));
        }

        // 6. Optional Reference 05_Engrenagem_26T_V2 clutch + standpipe phantom (assembly preview only)
        if (!definition.printLayout && definition.showReferenceGear)
        {
            buildReferenceClutchAndPipe(context, id + "refGear");
        }
    });

/* -------------------------------------------------------------------------
 * Helpers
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

function doIntersect(context is Context, id is Id, bodies is array) returns Query
{
    opBoolean(context, id, {
        "operationType" : BooleanOperationType.INTERSECTION,
        "tools" : qUnion(bodies)
    });
    return qUnion([bodies[0], qCreatedBy(id, EntityType.BODY)]);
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
        if (abs(c.radius / millimeter - targetRmm) < 0.12 && abs(zMid - targetZMidMm) < 2.0)
        {
            return f;
        }
    }
    throw regenError("Cylinder face not found for ThreadCreator at R=" ~ targetRmm ~ ", Z=" ~ targetZMidMm);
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

/* -------------------------------------------------------------------------
 * 1. 01_Camisa_Roscada_Motor: Upright-printable M22x2.5 + Double-D Sleeve
 * ------------------------------------------------------------------------- */
function buildThreadedSleeve(context is Context, id is Id,
                             bercoOD is ValueWithUnits, sleeveOD is ValueWithUnits,
                             tubeBoreDia is ValueWithUnits, maleMajorD is ValueWithUnits,
                             threadPitch is ValueWithUnits,
                             flatXMin is ValueWithUnits, flatXMax is ValueWithUnits) returns Query
{
    const zAxis   = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));
    const xzPlane = plane(vector(0, 0, 0) * millimeter, vector(0, -1, 0), vector(1, 0, 0));

    const rBerco  = bercoOD / 2;
    const rSleeve = sleeveOD / 2;
    const rMale   = maleMajorD / 2; // 11.0 mm
    const zThrBot = 90.5 * millimeter;
    const zThrTop = 139.0 * millimeter;
    const zTipTop = 140.5 * millimeter;

    // 1. Revolved outer blank (includes 45-deg fiberglass clearance bevel + Ø36 mm thrust boss + thread blank)
    var sk = newSketchOnPlane(context, id + "skBlank", { "sketchPlane" : xzPlane });
    skPolyline(sk, "prof", {
        "points" : [
            vector(0 * millimeter,            0.0 * millimeter),
            vector(rBerco - 0.8 * millimeter, 0.0 * millimeter),
            vector(rBerco,                    0.8 * millimeter),
            vector(rBerco,                    14.5 * millimeter),
            vector(rBerco - 4.0 * millimeter, 18.5 * millimeter),
            vector(18.0 * millimeter,         18.5 * millimeter),
            vector(18.0 * millimeter,         19.0 * millimeter),
            vector(rSleeve,                   19.0 * millimeter),
            vector(rSleeve,                   90.0 * millimeter),
            vector(rMale,                     zThrBot),
            vector(rMale,                     zThrTop),
            vector(rMale - 1.5 * millimeter,  zTipTop),
            vector(0 * millimeter,            zTipTop),
            vector(0 * millimeter,            0.0 * millimeter)
        ]
    });
    skSolve(sk);
    opRevolve(context, id + "revBlank", {
        "entities" : qSketchRegion(id + "skBlank"),
        "axis" : zAxis,
        "angleForward" : 360 * degree
    });
    opDeleteBodies(context, id + "delSkBlank", {
        "entities" : qCreatedBy(id + "skBlank", EntityType.BODY)
    });

    // 2. Subtract thruster pill pocket, 2x M3 screw holes, 2x O-ring grooves, and central tube bore BEFORE threading
    var cuts = [];
    cuts = append(cuts, makePillZ(context, id + "pillPocket",
        0.0 * millimeter, 0.0 * millimeter,
        50.0 * millimeter, 10.0 * millimeter,
        -1.0 * millimeter, 5.0 * millimeter));

    const thrX = [-20.0 * millimeter, 20.0 * millimeter];
    for (var i = 0; i < 2; i += 1)
    {
        fCylinder(context, id + ("thrHole" ~ i), {
            "bottomCenter" : vector(thrX[i], 0.0 * millimeter, -1.0 * millimeter),
            "topCenter"    : vector(thrX[i], 0.0 * millimeter, 18.0 * millimeter),
            "radius"       : 1.30 * millimeter
        });
        cuts = append(cuts, qCreatedBy(id + ("thrHole" ~ i), EntityType.BODY));
    }

    const grooveZ = [34.0 * millimeter, 64.0 * millimeter];
    for (var i = 0; i < 2; i += 1)
    {
        fCylinder(context, id + ("grvOut" ~ i), {
            "bottomCenter" : vector(0.0 * millimeter, 0.0 * millimeter, grooveZ[i]),
            "topCenter"    : vector(0.0 * millimeter, 0.0 * millimeter, grooveZ[i] + 2.2 * millimeter),
            "radius"       : rSleeve + 1.0 * millimeter
        });
        fCylinder(context, id + ("grvIn" ~ i), {
            "bottomCenter" : vector(0.0 * millimeter, 0.0 * millimeter, grooveZ[i] - 0.5 * millimeter),
            "topCenter"    : vector(0.0 * millimeter, 0.0 * millimeter, grooveZ[i] + 2.7 * millimeter),
            "radius"       : rSleeve - 1.3 * millimeter
        });
        var ring = doSubtract(context, id + ("grvRing" ~ i),
            qCreatedBy(id + ("grvOut" ~ i), EntityType.BODY),
            [qCreatedBy(id + ("grvIn" ~ i), EntityType.BODY)]);
        cuts = append(cuts, ring);
    }

    fCylinder(context, id + "tubeBore", {
        "bottomCenter" : vector(0.0 * millimeter, 0.0 * millimeter, -1.0 * millimeter),
        "topCenter"    : vector(0.0 * millimeter, 0.0 * millimeter, zTipTop + 1.5 * millimeter),
        "radius"       : tubeBoreDia / 2
    });
    cuts = append(cuts, qCreatedBy(id + "tubeBore", EntityType.BODY));

    var blankCut = doSubtract(context, id + "cutPreThread",
        qCreatedBy(id + "revBlank", EntityType.BODY), cuts);

    // 3. Apply external M22 x 2.5 mm ThreadCreator on uninterrupted rMale cylinder
    const zMidMm = ((zThrBot + zThrTop) / 2) / millimeter;
    var maleFace = findCylFace(context, blankCut, rMale / millimeter, zMidMm);
    TC::threadCreator(context, id + "threadMale", {
        "refChoice" : maleFace,
        "threadProfile" : TC::ThreadProfile.ANSI_STD,
        "leftHanded" : false,
        "screwfriendlyname" : "Shaft_M22x2.5_Male",
        "majorDiameter" : maleMajorD,
        "internalThreads" : false,
        "diameterType" : TC::DiameterType.MAJOR,
        "p" : threadPitch,
        "oppositeEnd" : false,
        "numStarts" : 1,
        "lengthType" : TC::LengthSelectionType.FULL,
        "numTurns" : 18,
        "length" : (zThrTop - zThrBot),
        "taperFirstEnd" : true,
        "taperFirstEndAngle" : 45 * degree,
        "leadInPitches" : 0.75
    });

    // 4. Cut asymmetric double-D longitudinal anti-rotation flats AFTER ThreadCreator
    fCuboid(context, id + "flatL", {
        "corner1" : vector(-15.0 * millimeter, -15.0 * millimeter, 91.5 * millimeter),
        "corner2" : vector(flatXMin,            15.0 * millimeter, zTipTop + 1.5 * millimeter)
    });
    fCuboid(context, id + "flatR", {
        "corner1" : vector(flatXMax,           -15.0 * millimeter, 91.5 * millimeter),
        "corner2" : vector(15.0 * millimeter,   15.0 * millimeter, zTipTop + 1.5 * millimeter)
    });

    return doSubtract(context, id + "cutFlats", blankCut, [
        qCreatedBy(id + "flatL", EntityType.BODY),
        qCreatedBy(id + "flatR", EntityType.BODY)
    ]);
}

/* -------------------------------------------------------------------------
 * 2. 02_Acoplador_Deslizante_26T: Sliding Double-D Hub + 26T Drive Tangs
 * ------------------------------------------------------------------------- */
function buildSlidingCoupler(context is Context, id is Id,
                             maleMajorD is ValueWithUnits, couplerClr is ValueWithUnits,
                             flatXMin is ValueWithUnits, flatXMax is ValueWithUnits) returns Query
{
    const c = couplerClr;
    const rMale = maleMajorD / 2;

    // Upper collar (Ø 40.0 mm, Z = 102.0..111.0 mm)
    fCylinder(context, id + "collar", {
        "bottomCenter" : vector(0.0 * millimeter, 0.0 * millimeter, 102.0 * millimeter),
        "topCenter"    : vector(0.0 * millimeter, 0.0 * millimeter, 111.0 * millimeter),
        "radius"       : 20.0 * millimeter
    });

    // Asymmetric downward tangs contoured to R = 19.8 mm, engaging 05_Engrenagem_26T_V2 slots
    fCuboid(context, id + "tLBox", {
        "corner1" : vector(-20.5 * millimeter, -15.0 * millimeter, 96.25 * millimeter),
        "corner2" : vector(-14.0 * millimeter - c, 15.0 * millimeter, 102.25 * millimeter)
    });
    fCylinder(context, id + "tLCyl", {
        "bottomCenter" : vector(0.0 * millimeter, 0.0 * millimeter, 96.25 * millimeter),
        "topCenter"    : vector(0.0 * millimeter, 0.0 * millimeter, 102.25 * millimeter),
        "radius"       : 19.8 * millimeter
    });
    var tangL = doIntersect(context, id + "tangL", [
        qCreatedBy(id + "tLBox", EntityType.BODY),
        qCreatedBy(id + "tLCyl", EntityType.BODY)
    ]);

    fCuboid(context, id + "tRBox", {
        "corner1" : vector(15.5 * millimeter + c, -15.0 * millimeter, 96.25 * millimeter),
        "corner2" : vector(20.5 * millimeter, 15.0 * millimeter, 102.25 * millimeter)
    });
    fCylinder(context, id + "tRCyl", {
        "bottomCenter" : vector(0.0 * millimeter, 0.0 * millimeter, 96.25 * millimeter),
        "topCenter"    : vector(0.0 * millimeter, 0.0 * millimeter, 102.25 * millimeter),
        "radius"       : 19.8 * millimeter
    });
    var tangR = doIntersect(context, id + "tangR", [
        qCreatedBy(id + "tRBox", EntityType.BODY),
        qCreatedBy(id + "tRCyl", EntityType.BODY)
    ]);

    var body = doUnion(context, id + "addCoupler", [
        qCreatedBy(id + "collar", EntityType.BODY),
        tangL,
        tangR
    ]);

    // Sliding asymmetric double-D bore plug tool (clears M22 crests cleanly)
    fCylinder(context, id + "ddCyl", {
        "bottomCenter" : vector(0.0 * millimeter, 0.0 * millimeter, 101.0 * millimeter),
        "topCenter"    : vector(0.0 * millimeter, 0.0 * millimeter, 112.0 * millimeter),
        "radius"       : rMale + c + 0.10 * millimeter
    });
    fCuboid(context, id + "ddBox", {
        "corner1" : vector(flatXMin - c, -15.0 * millimeter, 101.0 * millimeter),
        "corner2" : vector(flatXMax + c,  15.0 * millimeter, 112.0 * millimeter)
    });
    var ddPlug = doIntersect(context, id + "ddPlug", [
        qCreatedBy(id + "ddCyl", EntityType.BODY),
        qCreatedBy(id + "ddBox", EntityType.BODY)
    ]);

    // Small -X visual index notch on outer rim (clear of Ø38 nut seat R <= 18.2 mm)
    fCuboid(context, id + "idxNotch", {
        "corner1" : vector(-20.5 * millimeter, -1.2 * millimeter, 108.5 * millimeter),
        "corner2" : vector(-18.8 * millimeter,  1.2 * millimeter, 111.5 * millimeter)
    });

    return doSubtract(context, id + "cutCoupler", body, [
        ddPlug,
        qCreatedBy(id + "idxNotch", EntityType.BODY)
    ]);
}

/* -------------------------------------------------------------------------
 * 3. 03_Porca_Afinacao_M22: Fluted Finger-Grip M22x2.5 Tension Nut
 * ------------------------------------------------------------------------- */
function buildTensionNut(context is Context, id is Id,
                         femaleMajorD is ValueWithUnits, threadPitch is ValueWithUnits) returns Query
{
    const zAxis   = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));
    const xzPlane = plane(vector(0, 0, 0) * millimeter, vector(0, -1, 0), vector(1, 0, 0));

    const rFem = femaleMajorD / 2; // 11.25 mm
    const rOut = 19.0 * millimeter;
    const zBot = 111.0 * millimeter;
    const zTop = 121.0 * millimeter;

    var sk = newSketchOnPlane(context, id + "skNut", { "sketchPlane" : xzPlane });
    skPolyline(sk, "prof", {
        "points" : [
            vector(rFem + 1.0 * millimeter, zBot),
            vector(rOut - 0.8 * millimeter, zBot),
            vector(rOut,                    zBot + 0.8 * millimeter),
            vector(rOut,                    zTop - 0.8 * millimeter),
            vector(rOut - 0.8 * millimeter, zTop),
            vector(rFem + 1.0 * millimeter, zTop),
            vector(rFem,                    zTop - 1.0 * millimeter),
            vector(rFem,                    zBot + 1.0 * millimeter),
            vector(rFem + 1.0 * millimeter, zBot)
        ]
    });
    skSolve(sk);
    opRevolve(context, id + "revNut", {
        "entities" : qSketchRegion(id + "skNut"),
        "axis" : zAxis,
        "angleForward" : 360 * degree
    });
    opDeleteBodies(context, id + "delSkNut", {
        "entities" : qCreatedBy(id + "skNut", EntityType.BODY)
    });

    // 12x finger flutes around outer perimeter
    var flutes = [];
    for (var k = 0; k < 12; k += 1)
    {
        const ang = (k * 30.0) * degree;
        const cx = 20.5 * millimeter * cos(ang);
        const cy = 20.5 * millimeter * sin(ang);
        fCylinder(context, id + ("fl" ~ k), {
            "bottomCenter" : vector(cx, cy, zBot - 1.0 * millimeter),
            "topCenter"    : vector(cx, cy, zTop + 1.0 * millimeter),
            "radius"       : 3.2 * millimeter
        });
        flutes = append(flutes, qCreatedBy(id + ("fl" ~ k), EntityType.BODY));
    }

    var nutBody = doSubtract(context, id + "cutFlutes",
        qCreatedBy(id + "revNut", EntityType.BODY), flutes);

    // Internal M22.5 x 2.5 mm female ThreadCreator
    const zMidMm = ((zBot + zTop) / 2) / millimeter;
    var femFace = findCylFace(context, nutBody, rFem / millimeter, zMidMm);
    TC::threadCreator(context, id + "threadNut", {
        "refChoice" : femFace,
        "threadProfile" : TC::ThreadProfile.ANSI_STD,
        "leftHanded" : false,
        "screwfriendlyname" : "TensionNut_M22.5x2.5_Female",
        "majorDiameter" : femaleMajorD,
        "internalThreads" : true,
        "diameterType" : TC::DiameterType.MAJOR,
        "p" : threadPitch,
        "oppositeEnd" : false,
        "numStarts" : 1,
        "lengthType" : TC::LengthSelectionType.FULL,
        "numTurns" : 4,
        "length" : (zTop - zBot - 2.0 * millimeter),
        "taperFirstEnd" : true,
        "taperFirstEndAngle" : 45 * degree,
        "leadInPitches" : 0.75
    });

    return nutBody;
}

/* -------------------------------------------------------------------------
 * 4. 04_ContraPorca_M22: Hex Jam Locknut (AF 32 mm, H = 8.0 mm)
 * ------------------------------------------------------------------------- */
function buildJamNut(context is Context, id is Id,
                     femaleMajorD is ValueWithUnits, threadPitch is ValueWithUnits) returns Query
{
    const zAxis   = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));
    const xzPlane = plane(vector(0, 0, 0) * millimeter, vector(0, -1, 0), vector(1, 0, 0));

    const rFem = femaleMajorD / 2; // 11.25 mm
    const rOut = 18.6 * millimeter;
    const zBot = 121.0 * millimeter;
    const zTop = 129.0 * millimeter;

    var sk = newSketchOnPlane(context, id + "skJam", { "sketchPlane" : xzPlane });
    skPolyline(sk, "prof", {
        "points" : [
            vector(rFem + 1.0 * millimeter, zBot),
            vector(rOut - 0.8 * millimeter, zBot),
            vector(rOut,                    zBot + 0.8 * millimeter),
            vector(rOut,                    zTop - 0.8 * millimeter),
            vector(rOut - 0.8 * millimeter, zTop),
            vector(rFem + 1.0 * millimeter, zTop),
            vector(rFem,                    zTop - 1.0 * millimeter),
            vector(rFem,                    zBot + 1.0 * millimeter),
            vector(rFem + 1.0 * millimeter, zBot)
        ]
    });
    skSolve(sk);
    opRevolve(context, id + "revJam", {
        "entities" : qSketchRegion(id + "skJam"),
        "axis" : zAxis,
        "angleForward" : 360 * degree
    });
    opDeleteBodies(context, id + "delSkJam", {
        "entities" : qCreatedBy(id + "skJam", EntityType.BODY)
    });

    // Regular hexagonal prism (AF = 32.0 mm -> R_flat = 16.0 mm -> R_vertex = 18.475 mm)
    const rVertex = 16.0 * millimeter / cos(30 * degree);
    var hexPts = [];
    for (var k = 0; k <= 6; k += 1)
    {
        const ang = ((k % 6) * 60.0) * degree;
        hexPts = append(hexPts, vector(rVertex * cos(ang), rVertex * sin(ang)));
    }
    const hexPlane = plane(vector(0, 0, 120.5) * millimeter, vector(0, 0, 1), vector(1, 0, 0));
    var skHex = newSketchOnPlane(context, id + "skHex", { "sketchPlane" : hexPlane });
    skPolyline(skHex, "hex", { "points" : hexPts });
    skSolve(skHex);
    opExtrude(context, id + "extHex", {
        "entities" : qSketchRegion(id + "skHex"),
        "direction" : vector(0, 0, 1),
        "endBound" : BoundingType.BLIND,
        "endDepth" : 9.0 * millimeter
    });
    opDeleteBodies(context, id + "delSkHex", {
        "entities" : qCreatedBy(id + "skHex", EntityType.BODY)
    });

    var jamBody = doIntersect(context, id + "hexNut", [
        qCreatedBy(id + "revJam", EntityType.BODY),
        qCreatedBy(id + "extHex", EntityType.BODY)
    ]);

    // Internal M22.5 x 2.5 mm female ThreadCreator
    const zMidMm = ((zBot + zTop) / 2) / millimeter;
    var femFace = findCylFace(context, jamBody, rFem / millimeter, zMidMm);
    TC::threadCreator(context, id + "threadJam", {
        "refChoice" : femFace,
        "threadProfile" : TC::ThreadProfile.ANSI_STD,
        "leftHanded" : false,
        "screwfriendlyname" : "JamNut_M22.5x2.5_Female",
        "majorDiameter" : femaleMajorD,
        "internalThreads" : true,
        "diameterType" : TC::DiameterType.MAJOR,
        "p" : threadPitch,
        "oppositeEnd" : false,
        "numStarts" : 1,
        "lengthType" : TC::LengthSelectionType.FULL,
        "numTurns" : 3,
        "length" : (zTop - zBot - 2.0 * millimeter),
        "taperFirstEnd" : true,
        "taperFirstEndAngle" : 45 * degree,
        "leadInPitches" : 0.75
    });

    return jamBody;
}

/* -------------------------------------------------------------------------
 * 5. 05_Anilha_Encosto_Fundo: Sacrificial Pocket Ceiling Thrust Washer
 * ------------------------------------------------------------------------- */
function buildThrustWasher(context is Context, id is Id) returns Query
{
    const zAxis   = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));
    const xzPlane = plane(vector(0, 0, 0) * millimeter, vector(0, -1, 0), vector(1, 0, 0));

    const rIn  = 11.9 * millimeter; // Ø 23.8 mm
    const rOut = 22.0 * millimeter; // Ø 44.0 mm
    const zBot = 19.0 * millimeter;
    const zTop = 20.5 * millimeter;

    var sk = newSketchOnPlane(context, id + "skW", { "sketchPlane" : xzPlane });
    skPolyline(sk, "prof", {
        "points" : [
            vector(rIn,                    zBot),
            vector(rOut,                   zBot),
            vector(rOut,                   zTop - 0.5 * millimeter),
            vector(rOut - 0.5 * millimeter, zTop),
            vector(rIn,                    zTop),
            vector(rIn,                    zBot)
        ]
    });
    skSolve(sk);
    opRevolve(context, id + "revW", {
        "entities" : qSketchRegion(id + "skW"),
        "axis" : zAxis,
        "angleForward" : 360 * degree
    });
    opDeleteBodies(context, id + "delSkW", {
        "entities" : qCreatedBy(id + "skW", EntityType.BODY)
    });
    return qCreatedBy(id + "revW", EntityType.BODY);
}

/* -------------------------------------------------------------------------
 * 6. Reference Phantoms: Existing 05_Engrenagem_26T_V2 Clutch + Standpipe
 * ------------------------------------------------------------------------- */
function buildReferenceClutchAndPipe(context is Context, id is Id)
{
    // A. REF_Engrenagem_26T_Clutch (Z = 82..102 mm, Ø40 mm upper clutch + slots)
    fCylinder(context, id + "hub26", {
        "bottomCenter" : vector(0.0 * millimeter, 0.0 * millimeter, 82.0 * millimeter),
        "topCenter"    : vector(0.0 * millimeter, 0.0 * millimeter, 95.2 * millimeter),
        "radius"       : 17.0 * millimeter
    });
    fCylinder(context, id + "clutch26", {
        "bottomCenter" : vector(0.0 * millimeter, 0.0 * millimeter, 95.0 * millimeter),
        "topCenter"    : vector(0.0 * millimeter, 0.0 * millimeter, 102.0 * millimeter),
        "radius"       : 20.0 * millimeter
    });
    var ref26Solid = doUnion(context, id + "add26", [
        qCreatedBy(id + "hub26", EntityType.BODY),
        qCreatedBy(id + "clutch26", EntityType.BODY)
    ]);

    fCylinder(context, id + "bore26", {
        "bottomCenter" : vector(0.0 * millimeter, 0.0 * millimeter, 80.0 * millimeter),
        "topCenter"    : vector(0.0 * millimeter, 0.0 * millimeter, 104.0 * millimeter),
        "radius"       : 11.8 * millimeter
    });
    fCuboid(context, id + "slotL", {
        "corner1" : vector(-21.0 * millimeter, -22.0 * millimeter, 96.0 * millimeter),
        "corner2" : vector(-14.0 * millimeter,  22.0 * millimeter, 103.5 * millimeter)
    });
    fCuboid(context, id + "slotR", {
        "corner1" : vector(15.5 * millimeter, -22.0 * millimeter, 96.0 * millimeter),
        "corner2" : vector(21.0 * millimeter,  22.0 * millimeter, 103.5 * millimeter)
    });
    var ref26Final = doSubtract(context, id + "cut26", ref26Solid, [
        qCreatedBy(id + "bore26", EntityType.BODY),
        qCreatedBy(id + "slotL", EntityType.BODY),
        qCreatedBy(id + "slotR", EntityType.BODY)
    ]);
    nameAndColor(context, ref26Final, "REF_Engrenagem_26T_Clutch", color(0.45, 0.52, 0.62, 0.40));

    // B. REF_Tubagem_Quadrante (Standpipe OD 34 mm / ID 23.6 mm, Z = 20.5..82.0 mm)
    fCylinder(context, id + "pipeOut", {
        "bottomCenter" : vector(0.0 * millimeter, 0.0 * millimeter, 20.5 * millimeter),
        "topCenter"    : vector(0.0 * millimeter, 0.0 * millimeter, 82.0 * millimeter),
        "radius"       : 17.0 * millimeter
    });
    fCylinder(context, id + "pipeIn", {
        "bottomCenter" : vector(0.0 * millimeter, 0.0 * millimeter, 19.5 * millimeter),
        "topCenter"    : vector(0.0 * millimeter, 0.0 * millimeter, 83.0 * millimeter),
        "radius"       : 11.8 * millimeter
    });
    var refPipe = doSubtract(context, id + "cutPipe",
        qCreatedBy(id + "pipeOut", EntityType.BODY),
        [qCreatedBy(id + "pipeIn", EntityType.BODY)]);
    nameAndColor(context, refPipe, "REF_Tubagem_Quadrante", color(0.55, 0.58, 0.62, 0.30));
}
