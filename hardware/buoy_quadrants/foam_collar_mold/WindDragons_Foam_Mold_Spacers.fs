FeatureScript 3112;
import(path : "onshape/std/common.fs", version : "3112.0");

/*
 * WindDragons Rover - Modular Stackable Seam Spacers for Polyurethane Foam Collar Mold
 *
 * Drop-in companion for the already-printed 8x 45-deg mold segments (01_Molde_Espuma_45deg_x8).
 * Inserts cleanly between mold bolt flanges to expand the mold ring radially around a
 * fiberglass-reinforced buoy hull without reprinting the mold segments.
 *
 * Geometry matching WindDragons_Foam_Collar_Mold.fs:
 *   - Exact C-channel + flange cross-section (60.75 mm wide x 99.80 mm tall), flat on Z_bed = 0
 *   - 3x M4 clearance bores (Ø 4.40 mm + chamfers) aligned with flange bolt holes
 *   - Thickness >= 5.0 mm : self-aligning stackable spacer with 2x Side-B conical pins on top
 *                           and 2x Side-A blind conical sockets on bottom
 *   - Thickness <  5.0 mm : thin shim with 2x Ø 6.80 mm through-holes for Side-B pins
 *   - 100% support-free on Bambu Lab X1 Carbon (256 x 256 mm build plate)
 */

export const FOAM_THICK_BOUNDS   = { (millimeter) : [15.0, 35.0, 60.0] } as LengthBoundSpec;
export const HULL_CLR_BOUNDS     = { (millimeter) : [0.0, 0.5, 2.0] } as LengthBoundSpec;
export const CUSTOM_THICK_BOUNDS = { (millimeter) : [1.5, 5.0, 30.0] } as LengthBoundSpec;
export const COPY_COUNT_BOUNDS   = { (unitless) : [1, 4, 8] } as IntegerBoundSpec;

annotation { "Feature Type Name" : "WindDragons Foam Mold Spacers" }
export const windDragonsFoamMoldSpacers = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Mold Foam Radial Thickness (match printed mold)" }
        isLength(definition.foamThick, FOAM_THICK_BOUNDS);

        annotation { "Name" : "Mold Hull Radial Clearance (match printed mold)" }
        isLength(definition.hullClearance, HULL_CLR_BOUNDS);

        annotation { "Name" : "Modular Starter Kit Mode (2, 3, 5, 8 mm)", "Default" : true }
        definition.kitMode is boolean;

        annotation { "Name" : "Custom Spacer Thickness (when Kit Mode = false)" }
        isLength(definition.customThick, CUSTOM_THICK_BOUNDS);

        annotation { "Name" : "Batch Copy Count (1-8, when Kit Mode = false)" }
        isInteger(definition.copyCount, COPY_COUNT_BOUNDS);
    }
    {
        // Shared mold mating dimensions (identical to WindDragons_Foam_Collar_Mold.fs)
        const rHull       = 234.0 * millimeter;
        const zCylBot     = 24.0 * millimeter;
        const zCylTop     = 111.8 * millimeter;
        const topBotT     = 6.0 * millimeter;
        const zBot        = zCylBot - topBotT; // 18.0 mm
        const zTop        = zCylTop + topBotT; // 117.8 mm
        const wallT       = 5.0 * millimeter;
        const chamferFoam = 10.0 * millimeter;

        const rCavIn      = rHull + definition.hullClearance;
        const rCavOut     = rHull + definition.foamThick;
        const rOut        = rCavOut + wallT;
        const rFlangeOut  = rOut + 20.0 * millimeter;
        const rBolt       = rOut + 10.0 * millimeter;

        const rLipBot = (210.0 + sqrt(24.0 * 24.0 - 6.0 * 6.0)) * millimeter + definition.hullClearance;
        const rLipTop = (219.0 + sqrt(15.0 * 15.0 - 6.0 * 6.0)) * millimeter + definition.hullClearance;

        const dims = {
            "rLipBot" : rLipBot,
            "rLipTop" : rLipTop,
            "rCavIn" : rCavIn,
            "rCavOut" : rCavOut,
            "rFlangeOut" : rFlangeOut,
            "rBolt" : rBolt,
            "zBot" : zBot,
            "zTop" : zTop,
            "zCylBot" : zCylBot,
            "zCylTop" : zCylTop,
            "chamferFoam" : chamferFoam
        };

        if (definition.kitMode)
        {
            const specs = [
                { "thick" : 2.0 * millimeter, "ox" : 0.0 * millimeter,  "oy" : 0.0 * millimeter,   "name" : "01_Espacador_2mm", "col" : color(0.16, 0.56, 0.88) },
                { "thick" : 3.0 * millimeter, "ox" : 64.0 * millimeter, "oy" : 0.0 * millimeter,   "name" : "02_Espacador_3mm", "col" : color(0.18, 0.66, 0.38) },
                { "thick" : 5.0 * millimeter, "ox" : 0.0 * millimeter,  "oy" : 104.0 * millimeter, "name" : "03_Espacador_5mm", "col" : color(0.95, 0.48, 0.12) },
                { "thick" : 8.0 * millimeter, "ox" : 64.0 * millimeter, "oy" : 104.0 * millimeter, "name" : "04_Espacador_8mm", "col" : color(0.85, 0.24, 0.20) }
            ];
            for (var k = 0; k < size(specs); k += 1)
            {
                const s = specs[k];
                var part = buildSpacerPart(context, id + ("kit" ~ k), dims, s.thick, s.ox, s.oy);
                nameAndColor(context, part, s.name, s.col);
            }
        }
        else
        {
            const thick = definition.customThick;
            const n = definition.copyCount;
            const tLabel = round((thick / millimeter) * 10) / 10;
            const col = (thick >= 5.0 * millimeter) ? color(0.95, 0.48, 0.12) : color(0.16, 0.56, 0.88);
            const pitchX = 63.0 * millimeter;
            const pitchY = 104.0 * millimeter;

            for (var k = 0; k < n; k += 1)
            {
                const colIdx = k % 4;
                const rowIdx = floor(k / 4);
                const ox = colIdx * pitchX;
                const oy = rowIdx * pitchY;
                var part = buildSpacerPart(context, id + ("bat" ~ k), dims, thick, ox, oy);
                nameAndColor(context, part, "01_Espacador_" ~ tLabel ~ "mm_" ~ (k + 1), col);
            }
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

function ptXY(dims is map, ox is ValueWithUnits, oy is ValueWithUnits, r is ValueWithUnits, z is ValueWithUnits) returns Vector
{
    return vector(ox + (r - dims.rLipTop), oy + (z - dims.zBot));
}

/* -------------------------------------------------------------------------
 * Build One Flat-Printed Spacer Segment (Z_bed = 0, 0% Supports)
 * ------------------------------------------------------------------------- */
function buildSpacerPart(context is Context, id is Id, dims is map,
                         thick is ValueWithUnits, ox is ValueWithUnits, oy is ValueWithUnits) returns Query
{
    const xyPlane = plane(vector(0, 0, 0) * millimeter, vector(0, 0, 1), vector(1, 0, 0));

    // 1. Exact C-channel + radial flange silhouette extruded +Z from Z = 0 to Z = thick
    var sk = newSketchOnPlane(context, id + "sk", { "sketchPlane" : xyPlane });
    skPolyline(sk, "profile", {
        "points" : [
            ptXY(dims, ox, oy, dims.rLipBot,                    dims.zBot),
            ptXY(dims, ox, oy, dims.rFlangeOut,                 dims.zBot),
            ptXY(dims, ox, oy, dims.rFlangeOut,                 dims.zTop),
            ptXY(dims, ox, oy, dims.rLipTop,                    dims.zTop),
            ptXY(dims, ox, oy, dims.rCavIn,                     dims.zCylTop),
            ptXY(dims, ox, oy, dims.rCavOut - dims.chamferFoam, dims.zCylTop),
            ptXY(dims, ox, oy, dims.rCavOut,                    dims.zCylTop - dims.chamferFoam),
            ptXY(dims, ox, oy, dims.rCavOut,                    dims.zCylBot + dims.chamferFoam),
            ptXY(dims, ox, oy, dims.rCavOut - dims.chamferFoam, dims.zCylBot),
            ptXY(dims, ox, oy, dims.rCavIn,                     dims.zCylBot),
            ptXY(dims, ox, oy, dims.rLipBot,                    dims.zBot)
        ]
    });
    skSolve(sk);
    opExtrude(context, id + "ext", {
        "entities" : qSketchRegion(id + "sk"),
        "direction" : vector(0, 0, 1),
        "endBound" : BoundingType.BLIND,
        "endDepth" : thick
    });
    opDeleteBodies(context, id + "delSk", {
        "entities" : qCreatedBy(id + "sk", EntityType.BODY)
    });

    var solid = qCreatedBy(id + "ext", EntityType.BODY);

    const xBolt = ox + (dims.rBolt - dims.rLipTop);
    const boltZs = [28.0 * millimeter, 67.9 * millimeter, 107.8 * millimeter];
    const pinZs  = [48.0 * millimeter, 87.8 * millimeter];
    const isStackable = (thick >= 5.0 * millimeter);

    // 2. If thick >= 5.0 mm: add 2x protruding conical alignment pins on top face (Z = thick)
    if (isStackable)
    {
        var pins = [solid];
        for (var i = 0; i < 2; i += 1)
        {
            const yPin = oy + (pinZs[i] - dims.zBot);
            fCone(context, id + ("pin" ~ i), {
                "bottomCenter" : vector(xBolt, yPin, thick - 0.5 * millimeter),
                "topCenter"    : vector(xBolt, yPin, thick + 3.0 * millimeter),
                "bottomRadius" : 3.20 * millimeter,
                "topRadius"    : 1.80 * millimeter
            });
            pins = append(pins, qCreatedBy(id + ("pin" ~ i), EntityType.BODY));
        }
        solid = doUnion(context, id + "addPins", pins);
    }

    // 3. Subtractions: 3x M4 through-bolt clearance bores + pin sockets / through-holes
    var cuts = [];
    const rClr = 2.20 * millimeter;
    for (var i = 0; i < 3; i += 1)
    {
        const yB = oy + (boltZs[i] - dims.zBot);
        fCylinder(context, id + ("bHole" ~ i), {
            "bottomCenter" : vector(xBolt, yB, -0.5 * millimeter),
            "topCenter"    : vector(xBolt, yB, thick + 0.5 * millimeter),
            "radius"       : rClr
        });
        fCone(context, id + ("bChBot" ~ i), {
            "bottomCenter" : vector(xBolt, yB, -0.1 * millimeter),
            "topCenter"    : vector(xBolt, yB,  0.4 * millimeter),
            "bottomRadius" : rClr + 0.5 * millimeter,
            "topRadius"    : rClr
        });
        fCone(context, id + ("bChTop" ~ i), {
            "bottomCenter" : vector(xBolt, yB, thick - 0.4 * millimeter),
            "topCenter"    : vector(xBolt, yB, thick + 0.1 * millimeter),
            "bottomRadius" : rClr,
            "topRadius"    : rClr + 0.5 * millimeter
        });
        cuts = append(cuts, qCreatedBy(id + ("bHole" ~ i), EntityType.BODY));
        cuts = append(cuts, qCreatedBy(id + ("bChBot" ~ i), EntityType.BODY));
        cuts = append(cuts, qCreatedBy(id + ("bChTop" ~ i), EntityType.BODY));
    }

    for (var i = 0; i < 2; i += 1)
    {
        const yPin = oy + (pinZs[i] - dims.zBot);
        if (isStackable)
        {
            // Blind conical socket on bottom face (Z = 0) matching Side A socket
            fCone(context, id + ("sock" ~ i), {
                "bottomCenter" : vector(xBolt, yPin, -0.5 * millimeter),
                "topCenter"    : vector(xBolt, yPin,  3.5 * millimeter),
                "bottomRadius" : 3.46 * millimeter,
                "topRadius"    : 1.75 * millimeter
            });
            fCone(context, id + ("sockTip" ~ i), {
                "bottomCenter" : vector(xBolt, yPin, 3.4 * millimeter),
                "topCenter"    : vector(xBolt, yPin, 4.6 * millimeter),
                "bottomRadius" : 1.85 * millimeter,
                "topRadius"    : 0.05 * millimeter
            });
            cuts = append(cuts, qCreatedBy(id + ("sock" ~ i), EntityType.BODY));
            cuts = append(cuts, qCreatedBy(id + ("sockTip" ~ i), EntityType.BODY));
        }
        else
        {
            // Thin shim (< 5 mm): clean Ø 6.80 mm through-hole for Side-B alignment pins
            fCylinder(context, id + ("pPass" ~ i), {
                "bottomCenter" : vector(xBolt, yPin, -0.5 * millimeter),
                "topCenter"    : vector(xBolt, yPin, thick + 0.5 * millimeter),
                "radius"       : 3.40 * millimeter
            });
            fCone(context, id + ("pCh" ~ i), {
                "bottomCenter" : vector(xBolt, yPin, -0.1 * millimeter),
                "topCenter"    : vector(xBolt, yPin,  0.4 * millimeter),
                "bottomRadius" : 3.90 * millimeter,
                "topRadius"    : 3.40 * millimeter
            });
            cuts = append(cuts, qCreatedBy(id + ("pPass" ~ i), EntityType.BODY));
            cuts = append(cuts, qCreatedBy(id + ("pCh" ~ i), EntityType.BODY));
        }
    }

    return doSubtract(context, id + "cutAll", solid, cuts);
}
