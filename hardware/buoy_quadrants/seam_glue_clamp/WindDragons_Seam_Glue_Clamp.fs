FeatureScript 3112;
import(path : "onshape/std/common.fs", version : "3112.0");

/*
 * WindDragons Rover - Slide-On C-Channel Seam Gluing Clamp Rail (1-Piece, 0% Supports)
 *
 * Companion assembly/gluing jig for the mated double L-flange anti-warp seam rib
 * on "quadrantes boia V2" (WindDragons_Buoy_Quadrants_V2.fs).
 *
 * Slides straight down the mated seam rib from the open top collar (R = 110 mm)
 * with no bolts or hardware, aligns and holds adjacent quadrants flush during
 * epoxy curing, keeps the glued seam line untouched via a central squeeze-out
 * relief channel, and extracts easily via the integrated collar-end pull-tab.
 *
 * Print Orientation (Bambu Lab X1 Carbon, 256 x 256 x 256 mm):
 *   - Stands upright flat on Z_bed = 0 (continuous XY perimeters around C-profile
 *     maximize anti-spread clamping stiffness; 0% supports across all features).
 *   - Default 4-pack spans 138.4 x 33.9 x 95.0 mm (one clamp per buoy seam).
 */

export const WALL_T_BOUNDS    = { (millimeter) : [3.0, 4.0, 5.0] } as LengthBoundSpec;
export const FIT_CLR_BOUNDS   = { (millimeter) : [0.05, 0.20, 0.50] } as LengthBoundSpec;
export const CLAMP_LEN_BOUNDS = { (millimeter) : [35.0, 95.0, 115.0] } as LengthBoundSpec;
export const COPY_COUNT_BOUNDS = { (unitless) : [1, 4, 4] } as IntegerBoundSpec;

annotation { "Feature Type Name" : "WindDragons Seam Glue Clamp" }
export const windDragonsSeamGlueClamp = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Quadrant Bulkhead Thickness (match V2)" }
        isLength(definition.bulkheadThick, WALL_T_BOUNDS);

        annotation { "Name" : "Per-Side Slip Fit Clearance" }
        isLength(definition.fitClearance, FIT_CLR_BOUNDS);

        annotation { "Name" : "Clamp Rail Length" }
        isLength(definition.clampLength, CLAMP_LEN_BOUNDS);

        annotation { "Name" : "Batch Copy Count (1-4)" }
        isInteger(definition.copyCount, COPY_COUNT_BOUNDS);

        annotation { "Name" : "Show Reference Seam Rib (Uncheck for Export)", "Default" : false }
        definition.showRefRib is boolean;
    }
    {
        // Exact perpendicular cross-section derived from WindDragons_Buoy_Quadrants_V2.fs
        // makeSlopedProfileLoft (slopeRate = 1.557349, ribW = 6.0 mm, ribH = 9.5 mm)
        const slopeRate = 1.557349;
        const normLen   = sqrt(1.0 + slopeRate * slopeRate);
        const cosSlope  = slopeRate / normLen; // 0.841462 (scales vertical rib heights to normal frame)

        const tWall  = definition.bulkheadThick;
        const ribW   = 6.0 * millimeter;
        const ribH   = 9.5 * millimeter;
        const uStem  = tWall;
        const uRib   = tWall + ribW;
        const hBevel = ribW * cosSlope; // 5.0488 mm
        const hTop   = ribH * cosSlope; // 7.9939 mm

        const c        = definition.fitClearance;
        const clampLen = definition.clampLength;

        const dims = {
            "cosSlope" : cosSlope,
            "ribW"     : ribW,
            "uStem"    : uStem,
            "uRib"     : uRib,
            "hBevel"   : hBevel,
            "hTop"     : hTop,
            "c"        : c,
            "clampLen" : clampLen
        };

        const pitchX = 36.0 * millimeter;
        for (var k = 0; k < definition.copyCount; k += 1)
        {
            const ox = k * pitchX;
            var clampBody = buildClampRail(context, id + ("rail" ~ k), dims, ox);
            nameAndColor(context, clampBody, "01_Calha_Colagem_Costura_" ~ (k + 1), color(0.10, 0.62, 0.78));
        }

        if (definition.showRefRib)
        {
            var refRib = buildReferenceSeamRib(context, id + "refRib", dims, 0.0 * millimeter);
            nameAndColor(context, refRib, "REF_Nervura_Costura", color(0.92, 0.50, 0.12, 0.45));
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

function makeInnerCavityPts(ox is ValueWithUnits, dims is map, clr is ValueWithUnits, hTopCut is ValueWithUnits) returns array
{
    const cosSlope   = dims.cosSlope;
    const ribW       = dims.ribW;
    const uStem      = dims.uStem;
    const uRib       = dims.uRib;
    const hBevel     = dims.hBevel;
    const hTop       = dims.hTop;

    const bevelLen   = sqrt(ribW * ribW + hBevel * hBevel);
    const bevelScale = bevelLen / ribW;

    const hGlue     = -clr - 2.8 * millimeter;
    const uGlueTop  = 3.0 * millimeter;
    const uGlueBot  = 2.2 * millimeter;
    const uBevelBot = uStem + (clr * bevelScale - clr) / cosSlope;
    const uSideIn   = uRib + clr;
    const hBevelIn  = cosSlope * (uSideIn - uStem) - clr * bevelScale;
    const hHookBot  = hTop + clr;
    const uHookIn   = uStem + clr + 0.25 * millimeter;

    return [
        vector(ox - uHookIn,  hTopCut),
        vector(ox - uHookIn,  hHookBot),
        vector(ox - uSideIn,  hHookBot),
        vector(ox - uSideIn,  hBevelIn),
        vector(ox - uBevelBot, -clr),
        vector(ox - uGlueTop, -clr),
        vector(ox - uGlueBot, hGlue),
        vector(ox + uGlueBot, hGlue),
        vector(ox + uGlueTop, -clr),
        vector(ox + uBevelBot, -clr),
        vector(ox + uSideIn,  hBevelIn),
        vector(ox + uSideIn,  hHookBot),
        vector(ox + uHookIn,  hHookBot),
        vector(ox + uHookIn,  hTopCut),
        vector(ox - uHookIn,  hTopCut)
    ];
}

function buildClampRail(context is Context, id is Id, dims is map, ox is ValueWithUnits) returns Query
{
    const cosSlope   = dims.cosSlope;
    const ribW       = dims.ribW;
    const uStem      = dims.uStem;
    const uRib       = dims.uRib;
    const hBevel     = dims.hBevel;
    const hTop       = dims.hTop;
    const c          = dims.c;
    const clampLen   = dims.clampLen;

    const bevelLen   = sqrt(ribW * ribW + hBevel * hBevel);
    const bevelScale = bevelLen / ribW;

    const hGlue     = -c - 2.8 * millimeter;
    const uGlueTop  = 3.0 * millimeter;
    const uGlueBot  = 2.2 * millimeter;
    const uBevelBot = uStem + (c * bevelScale - c) / cosSlope;
    const uSideIn   = uRib + c;
    const hBevelIn  = cosSlope * (uSideIn - uStem) - c * bevelScale;
    const hHookBot  = hTop + c;
    const uHookIn   = uStem + c + 0.25 * millimeter;
    const hHookTop  = hHookBot + 4.2 * millimeter;

    // Outer structural shell dimensions
    const wallSide  = 5.0 * millimeter;
    const wallBot   = 4.5 * millimeter;
    const uOut      = uSideIn + wallSide;
    const hOutBot   = hGlue - wallBot;
    const chBot     = 3.5 * millimeter;
    const chTop     = 1.5 * millimeter;

    const xyPlane = plane(vector(0, 0, 0) * millimeter, vector(0, 0, 1), vector(1, 0, 0));

    // 1. Main C-channel rail body extruded vertically Z = 0..clampLen
    var skMain = newSketchOnPlane(context, id + "skMain", { "sketchPlane" : xyPlane });
    skPolyline(skMain, "cprof", {
        "points" : [
            vector(ox - uOut + chBot, hOutBot),
            vector(ox + uOut - chBot, hOutBot),
            vector(ox + uOut,         hOutBot + chBot),
            vector(ox + uOut,         hHookTop - chTop),
            vector(ox + uOut - chTop, hHookTop),
            vector(ox + uHookIn,      hHookTop),
            vector(ox + uHookIn,      hHookBot),
            vector(ox + uSideIn,      hHookBot),
            vector(ox + uSideIn,      hBevelIn),
            vector(ox + uBevelBot,    -c),
            vector(ox + uGlueTop,     -c),
            vector(ox + uGlueBot,     hGlue),
            vector(ox - uGlueBot,     hGlue),
            vector(ox - uGlueTop,     -c),
            vector(ox - uBevelBot,    -c),
            vector(ox - uSideIn,      hBevelIn),
            vector(ox - uSideIn,      hHookBot),
            vector(ox - uHookIn,      hHookBot),
            vector(ox - uHookIn,      hHookTop),
            vector(ox - uOut + chTop, hHookTop),
            vector(ox - uOut,         hHookTop - chTop),
            vector(ox - uOut,         hOutBot + chBot),
            vector(ox - uOut + chBot, hOutBot)
        ]
    });
    skSolve(skMain);
    opExtrude(context, id + "extMain", {
        "entities" : qSketchRegion(id + "skMain"),
        "direction" : vector(0, 0, 1),
        "endBound" : BoundingType.BLIND,
        "endDepth" : clampLen
    });
    opDeleteBodies(context, id + "delSkMain", { "entities" : qCreatedBy(id + "skMain", EntityType.BODY) });

    // 2. Collar-end pull-tab on outer spine (flat on Z = 0..12 mm + 45-deg taper Z = 12..26 mm, 0% supports)
    const tabHalfW = 9.0 * millimeter;
    const tabDepth = 14.0 * millimeter;
    const sidePlane = plane(vector(ox - tabHalfW, 0 * millimeter, 0 * millimeter), vector(1, 0, 0), vector(0, 1, 0));
    var skTab = newSketchOnPlane(context, id + "skTab", { "sketchPlane" : sidePlane });
    skPolyline(skTab, "tab", {
        "points" : [
            vector(hOutBot - tabDepth, 0.0 * millimeter),
            vector(hOutBot + 1.0 * millimeter, 0.0 * millimeter),
            vector(hOutBot + 1.0 * millimeter, 26.0 * millimeter),
            vector(hOutBot,                    26.0 * millimeter),
            vector(hOutBot - tabDepth, 12.0 * millimeter),
            vector(hOutBot - tabDepth, 0.0 * millimeter)
        ]
    });
    skSolve(skTab);
    opExtrude(context, id + "extTab", {
        "entities" : qSketchRegion(id + "skTab"),
        "direction" : vector(1, 0, 0),
        "endBound" : BoundingType.BLIND,
        "endDepth" : 2 * tabHalfW
    });
    opDeleteBodies(context, id + "delSkTab", { "entities" : qCreatedBy(id + "skTab", EntityType.BODY) });

    var solid = doUnion(context, id + "uBody", [
        qCreatedBy(id + "extMain", EntityType.BODY),
        qCreatedBy(id + "extTab", EntityType.BODY)
    ]);

    // 3. Flared lead-in entry funnel cutout at Z = (clampLen - 2.0)..(clampLen + 0.2) mm (0% supports)
    const zFun0 = clampLen - 2.0 * millimeter;
    const zFun1 = clampLen + 0.2 * millimeter;
    const hTopCut = hHookTop + 2.0 * millimeter;

    var skF0 = newSketchOnPlane(context, id + "skF0", {
        "sketchPlane" : plane(vector(0 * millimeter, 0 * millimeter, zFun0), vector(0, 0, 1), vector(1, 0, 0))
    });
    skPolyline(skF0, "f0", { "points" : makeInnerCavityPts(ox, dims, c, hTopCut) });
    skSolve(skF0);

    var skF1 = newSketchOnPlane(context, id + "skF1", {
        "sketchPlane" : plane(vector(0 * millimeter, 0 * millimeter, zFun1), vector(0, 0, 1), vector(1, 0, 0))
    });
    skPolyline(skF1, "f1", { "points" : makeInnerCavityPts(ox, dims, c + 1.6 * millimeter, hTopCut) });
    skSolve(skF1);

    opLoft(context, id + "loftFunnel", {
        "profileSubqueries" : [qSketchRegion(id + "skF0"), qSketchRegion(id + "skF1")],
        "bodyType" : ToolBodyType.SOLID
    });
    opDeleteBodies(context, id + "delSkF", {
        "entities" : qUnion([
            qCreatedBy(id + "skF0", EntityType.BODY),
            qCreatedBy(id + "skF1", EntityType.BODY)
        ])
    });

    // 4. Horizontal Ø 8.0 mm finger/hook pull bore in collar-end pull-tab
    fCylinder(context, id + "pullBore", {
        "bottomCenter" : vector(ox - tabHalfW - 2.0 * millimeter, hOutBot - 7.5 * millimeter, 6.0 * millimeter),
        "topCenter"    : vector(ox + tabHalfW + 2.0 * millimeter, hOutBot - 7.5 * millimeter, 6.0 * millimeter),
        "radius"       : 4.0 * millimeter
    });

    return doSubtract(context, id + "subCuts", solid, [
        qCreatedBy(id + "loftFunnel", EntityType.BODY),
        qCreatedBy(id + "pullBore", EntityType.BODY)
    ]);
}

function buildReferenceSeamRib(context is Context, id is Id, dims is map, ox is ValueWithUnits) returns Query
{
    const uStem  = dims.uStem;
    const uRib   = dims.uRib;
    const hBevel = dims.hBevel;
    const hTop   = dims.hTop;
    const z0     = -8.0 * millimeter;
    const len    = dims.clampLen + 16.0 * millimeter;

    var sk = newSketchOnPlane(context, id + "sk", {
        "sketchPlane" : plane(vector(0 * millimeter, 0 * millimeter, z0), vector(0, 0, 1), vector(1, 0, 0))
    });
    skPolyline(sk, "rib", {
        "points" : [
            vector(ox - uStem, 18.0 * millimeter),
            vector(ox - uStem, hTop),
            vector(ox - uRib,  hTop),
            vector(ox - uRib,  hBevel),
            vector(ox - uStem, 0.0 * millimeter),
            vector(ox + uStem, 0.0 * millimeter),
            vector(ox + uRib,  hBevel),
            vector(ox + uRib,  hTop),
            vector(ox + uStem, hTop),
            vector(ox + uStem, 18.0 * millimeter),
            vector(ox - uStem, 18.0 * millimeter)
        ]
    });
    skSolve(sk);
    opExtrude(context, id + "ext", {
        "entities" : qSketchRegion(id + "sk"),
        "direction" : vector(0, 0, 1),
        "endBound" : BoundingType.BLIND,
        "endDepth" : len
    });
    opDeleteBodies(context, id + "delSk", { "entities" : qCreatedBy(id + "sk", EntityType.BODY) });
    return qCreatedBy(id + "ext", EntityType.BODY);
}
