FeatureScript 3112;
import(path : "onshape/std/common.fs", version : "3112.0");

/*
 * WindDragons Rover - Modular Polyurethane Foam Collar Injection Mold (8x 45-deg Segments)
 * Designed for Sika Boom P 1K PU foam, 30" adhesive vinyl release liner,
 * standard M4 brass heat-set inserts, and 0%-support Bambu Lab X1 Carbon printing.
 *
 * Reference Hull Geometry (from CAD_MEMORY.md):
 *   - Outer cylindrical wall: R = 234.00 mm (OD 468.0 mm), Z = 24.00 .. 111.80 mm
 *   - Bottom fillet: R24 centered at (210.0, 24.0) mm
 *   - Top fillet: R15 centered at (219.0, 111.8) mm
 *   - 45-deg segment angle (N=8): max overhang <= 45.0 deg on BOTH curved wall & radial flanges!
 */

export const FOAM_THICK_BOUNDS   = { (millimeter) : [15.0, 35.0, 60.0] } as LengthBoundSpec;
export const SEG_COUNT_BOUNDS    = { (unitless) : [6, 8, 12] } as IntegerBoundSpec;
export const HULL_CLR_BOUNDS     = { (millimeter) : [0.0, 0.5, 2.0] } as LengthBoundSpec;
export const INSERT_DIA_BOUNDS   = { (millimeter) : [5.0, 5.5, 6.2] } as LengthBoundSpec;
export const INJ_PORT_BOUNDS     = { (millimeter) : [6.0, 12.0, 18.0] } as LengthBoundSpec;
export const VENT_DIA_BOUNDS     = { (millimeter) : [2.0, 4.0, 8.0] } as LengthBoundSpec;

annotation { "Feature Type Name" : "WindDragons Foam Collar Mold" }
export const windDragonsFoamCollarMold = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Foam Radial Thickness" }
        isLength(definition.foamThick, FOAM_THICK_BOUNDS);

        annotation { "Name" : "Number of Mold Segments (8 = 45 deg)" }
        isInteger(definition.numSegments, SEG_COUNT_BOUNDS);

        annotation { "Name" : "Hull Radial Clearance (for Vinyl)" }
        isLength(definition.hullClearance, HULL_CLR_BOUNDS);

        annotation { "Name" : "M4 Brass Insert Bore Dia" }
        isLength(definition.insertBoreDia, INSERT_DIA_BOUNDS);

        annotation { "Name" : "Injection Port Dia (Sika Straw)" }
        isLength(definition.injPortDia, INJ_PORT_BOUNDS);

        annotation { "Name" : "Top Vent Hole Dia" }
        isLength(definition.ventDia, VENT_DIA_BOUNDS);

        annotation { "Name" : "Orient Flat on Build Plate (0 pct Supports)", "Default" : true }
        definition.printOrientation is boolean;

        annotation { "Name" : "Show Full 360 deg Assembly Preview (Uncheck for Export)", "Default" : false }
        definition.showFullRingPreview is boolean;

        annotation { "Name" : "Show Reference Buoy Hull Band (Uncheck for Export)", "Default" : false }
        definition.showRefBuoyRing is boolean;
    }
    {
        const zAxis   = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));
        const xzPlane = plane(vector(0, 0, 0) * millimeter, vector(0, -1, 0), vector(1, 0, 0));

        // 1. Key dimensions from buoy outer hull (CAD_MEMORY.md)
        const rHull       = 234.0 * millimeter;
        const zCylBot     = 24.0 * millimeter;
        const zCylTop     = 111.8 * millimeter;
        const topBotT     = 6.0 * millimeter;
        const zBot        = zCylBot - topBotT; // 18.0 mm
        const zTop        = zCylTop + topBotT; // 117.8 mm
        const wallT       = 5.0 * millimeter;
        const chamferFoam = 10.0 * millimeter;

        const rCavIn      = rHull + definition.hullClearance;               // 234.50 mm
        const rCavOut     = rHull + definition.foamThick;                   // 269.00 mm (OD 538 mm)
        const rOut        = rCavOut + wallT;                                // 274.00 mm
        const rFlangeIn   = rOut - 2.0 * millimeter;                        // 272.00 mm (solid overlap into outer wall)
        const rFlangeOut  = rOut + 20.0 * millimeter;                       // 294.00 mm
        const rBolt       = rOut + 10.0 * millimeter;                       // 284.00 mm

        // Bottom & top sealing lips hugging R24 (centered 210, 24) and R15 (centered 219, 111.8)
        const rLipBot = (210.0 + sqrt(24.0 * 24.0 - 6.0 * 6.0)) * millimeter + definition.hullClearance; // 233.74 mm
        const rLipTop = (219.0 + sqrt(15.0 * 15.0 - 6.0 * 6.0)) * millimeter + definition.hullClearance; // 233.25 mm

        const segAng = (360.0 / definition.numSegments) * degree;

        // 2. Main C-channel shell revolved by segAng (100% developable inner cavity for 30" vinyl)
        var skShell = newSketchOnPlane(context, id + "skShell", { "sketchPlane" : xzPlane });
        skPolyline(skShell, "shell", {
            "points" : [
                vector(rLipBot, zBot),
                vector(rOut, zBot),
                vector(rOut, zTop),
                vector(rLipTop, zTop),
                vector(rCavIn, zCylTop),
                vector(rCavOut - chamferFoam, zCylTop),
                vector(rCavOut, zCylTop - chamferFoam),
                vector(rCavOut, zCylBot + chamferFoam),
                vector(rCavOut - chamferFoam, zCylBot),
                vector(rCavIn, zCylBot),
                vector(rLipBot, zBot)
            ]
        });
        skSolve(skShell);
        opRevolve(context, id + "revShell", {
            "entities" : qSketchRegion(id + "skShell"),
            "axis" : zAxis,
            "angleForward" : segAng
        });
        opDeleteBodies(context, id + "delSkShell", {
            "entities" : qCreatedBy(id + "skShell", EntityType.BODY)
        });

        var addParts = [qCreatedBy(id + "revShell", EntityType.BODY)];

        // 3. 2x Continuous external stiffening ribs (Z = 43..53 and Z = 82.8..92.8, +7 mm radial)
        const ribCenters = [48.0 * millimeter, 87.8 * millimeter];
        for (var i = 0; i < 2; i += 1)
        {
            const zc = ribCenters[i];
            var skRib = newSketchOnPlane(context, id + ("skRib" ~ i), { "sketchPlane" : xzPlane });
            skPolyline(skRib, "rib", {
                "points" : [
                    vector(rOut - 1.0 * millimeter, zc - 5.0 * millimeter),
                    vector(rOut,                    zc - 5.0 * millimeter),
                    vector(rOut + 7.0 * millimeter, zc - 2.5 * millimeter),
                    vector(rOut + 7.0 * millimeter, zc + 2.5 * millimeter),
                    vector(rOut,                    zc + 5.0 * millimeter),
                    vector(rOut - 1.0 * millimeter, zc + 5.0 * millimeter),
                    vector(rOut - 1.0 * millimeter, zc - 5.0 * millimeter)
                ]
            });
            skSolve(skRib);
            opRevolve(context, id + ("revRib" ~ i), {
                "entities" : qSketchRegion(id + ("skRib" ~ i)),
                "axis" : zAxis,
                "angleForward" : segAng
            });
            opDeleteBodies(context, id + ("delSkRib" ~ i), {
                "entities" : qCreatedBy(id + ("skRib" ~ i), EntityType.BODY)
            });
            addParts = append(addParts, qCreatedBy(id + ("revRib" ~ i), EntityType.BODY));
        }

        // 4. Flat-backed radial bolt flanges
        // Side A (theta = 0 deg, 10.0 mm thick into +Y)
        fCuboid(context, id + "flangeA", {
            "corner1" : vector(rFlangeIn, 0.0 * millimeter, zBot),
            "corner2" : vector(rFlangeOut, 10.0 * millimeter, zTop)
        });
        addParts = append(addParts, qCreatedBy(id + "flangeA", EntityType.BODY));

        // Side B (theta = segAng, 8.0 mm thick into -Y_local, rotated by segAng)
        fCuboid(context, id + "flangeB", {
            "corner1" : vector(rFlangeIn, -8.0 * millimeter, zBot),
            "corner2" : vector(rFlangeOut, 0.0 * millimeter, zTop)
        });
        var qFlangeB = qCreatedBy(id + "flangeB", EntityType.BODY);
        opTransform(context, id + "rotFlangeB", {
            "bodies" : qFlangeB,
            "transform" : rotationAround(zAxis, segAng)
        });
        addParts = append(addParts, qFlangeB);

        // 2x Protruding conical alignment pins on Side B (Z = 48.0, 87.8 mm)
        const pinZs = [48.0 * millimeter, 87.8 * millimeter];
        for (var i = 0; i < 2; i += 1)
        {
            fCone(context, id + ("pinB" ~ i), {
                "bottomCenter" : vector(rBolt, -0.5 * millimeter, pinZs[i]),
                "topCenter"    : vector(rBolt,  3.0 * millimeter, pinZs[i]),
                "bottomRadius" : 3.20 * millimeter,
                "topRadius"    : 1.80 * millimeter
            });
            var qPin = qCreatedBy(id + ("pinB" ~ i), EntityType.BODY);
            opTransform(context, id + ("rotPin" ~ i), {
                "bodies" : qPin,
                "transform" : rotationAround(zAxis, segAng)
            });
            addParts = append(addParts, qPin);
        }

        opBoolean(context, id + "moldAdd", {
            "operationType" : BooleanOperationType.UNION,
            "tools" : qUnion(addParts)
        });
        var moldSolid = qUnion([addParts[0], qCreatedBy(id + "moldAdd", EntityType.BODY)]);

        // 5. Subtractions: M4 insert bores, Side A sockets, Side B clearance bores, top injection & vent ports
        var cuts = [];
        const boltZs = [28.0 * millimeter, 67.9 * millimeter, 107.8 * millimeter];
        const rIns = definition.insertBoreDia / 2;
        const rClr = 2.20 * millimeter; // Ø 4.40 mm M4 clearance

        for (var i = 0; i < 3; i += 1)
        {
            const zb = boltZs[i];

            // Side A: 0.5 mm entry chamfer -> Ø insertBoreDia x 8.0 mm -> 45-deg taper -> Ø 4.4 mm through-exit
            fCone(context, id + ("insCh" ~ i), {
                "bottomCenter" : vector(rBolt, -0.2 * millimeter, zb),
                "topCenter"    : vector(rBolt,  0.5 * millimeter, zb),
                "bottomRadius" : rIns + 0.7 * millimeter,
                "topRadius"    : rIns
            });
            fCylinder(context, id + ("insBody" ~ i), {
                "bottomCenter" : vector(rBolt, 0.4 * millimeter, zb),
                "topCenter"    : vector(rBolt, 8.5 * millimeter, zb),
                "radius"       : rIns
            });
            fCone(context, id + ("insTaper" ~ i), {
                "bottomCenter" : vector(rBolt, 8.4 * millimeter, zb),
                "topCenter"    : vector(rBolt, 9.1 * millimeter, zb),
                "bottomRadius" : rIns,
                "topRadius"    : rClr
            });
            fCylinder(context, id + ("insExit" ~ i), {
                "bottomCenter" : vector(rBolt, 9.0 * millimeter, zb),
                "topCenter"    : vector(rBolt, 10.5 * millimeter, zb),
                "radius"       : rClr
            });
            cuts = append(cuts, qCreatedBy(id + ("insCh" ~ i), EntityType.BODY));
            cuts = append(cuts, qCreatedBy(id + ("insBody" ~ i), EntityType.BODY));
            cuts = append(cuts, qCreatedBy(id + ("insTaper" ~ i), EntityType.BODY));
            cuts = append(cuts, qCreatedBy(id + ("insExit" ~ i), EntityType.BODY));

            // Side B: Ø 4.40 mm M4 clearance bore + 0.4 mm chamfers at both faces
            fCylinder(context, id + ("clrB" ~ i), {
                "bottomCenter" : vector(rBolt, -8.5 * millimeter, zb),
                "topCenter"    : vector(rBolt,  0.5 * millimeter, zb),
                "radius"       : rClr
            });
            fCone(context, id + ("clrChIn" ~ i), {
                "bottomCenter" : vector(rBolt, -8.2 * millimeter, zb),
                "topCenter"    : vector(rBolt, -7.6 * millimeter, zb),
                "bottomRadius" : rClr + 0.6 * millimeter,
                "topRadius"    : rClr
            });
            fCone(context, id + ("clrChOut" ~ i), {
                "bottomCenter" : vector(rBolt, -0.4 * millimeter, zb),
                "topCenter"    : vector(rBolt,  0.2 * millimeter, zb),
                "bottomRadius" : rClr,
                "topRadius"    : rClr + 0.6 * millimeter
            });
            var qClrB = qUnion([
                qCreatedBy(id + ("clrB" ~ i), EntityType.BODY),
                qCreatedBy(id + ("clrChIn" ~ i), EntityType.BODY),
                qCreatedBy(id + ("clrChOut" ~ i), EntityType.BODY)
            ]);
            opTransform(context, id + ("rotClr" ~ i), {
                "bodies" : qClrB,
                "transform" : rotationAround(zAxis, segAng)
            });
            cuts = append(cuts, qClrB);
        }

        // Side A: 2x blind conical alignment sockets (Ø 6.5 -> 3.5 mm + 45-deg tip)
        for (var i = 0; i < 2; i += 1)
        {
            const zp = pinZs[i];
            fCone(context, id + ("sockA" ~ i), {
                "bottomCenter" : vector(rBolt, -0.5 * millimeter, zp),
                "topCenter"    : vector(rBolt,  3.5 * millimeter, zp),
                "bottomRadius" : 3.46 * millimeter,
                "topRadius"    : 1.75 * millimeter
            });
            fCone(context, id + ("sockTipA" ~ i), {
                "bottomCenter" : vector(rBolt, 3.4 * millimeter, zp),
                "topCenter"    : vector(rBolt, 5.2 * millimeter, zp),
                "bottomRadius" : 1.85 * millimeter,
                "topRadius"    : 0.05 * millimeter
            });
            cuts = append(cuts, qCreatedBy(id + ("sockA" ~ i), EntityType.BODY));
            cuts = append(cuts, qCreatedBy(id + ("sockTipA" ~ i), EntityType.BODY));
        }

        // Top closed wall ports centered at R_port = (rCavIn + rCavOut - chamferFoam) / 2 (246.75 mm)
        const rPort = 0.5 * (rCavIn + (rCavOut - chamferFoam));
        var injAngles = [];
        var ventAngles = [];
        if (definition.numSegments <= 9)
        {
            injAngles  = [segAng / 3.0, 2.0 * segAng / 3.0];
            ventAngles = [5.5 * degree, segAng / 2.0, segAng - 5.5 * degree];
        }
        else
        {
            injAngles  = [segAng / 2.0];
            ventAngles = [5.5 * degree, segAng - 5.5 * degree];
        }

        for (var i = 0; i < size(injAngles); i += 1)
        {
            const a = injAngles[i];
            const px = rPort * cos(a);
            const py = rPort * sin(a);
            fCylinder(context, id + ("inj" ~ i), {
                "bottomCenter" : vector(px, py, zCylTop - 1.5 * millimeter),
                "topCenter"    : vector(px, py, zTop + 1.5 * millimeter),
                "radius"       : definition.injPortDia / 2
            });
            cuts = append(cuts, qCreatedBy(id + ("inj" ~ i), EntityType.BODY));
        }

        for (var i = 0; i < size(ventAngles); i += 1)
        {
            const a = ventAngles[i];
            const px = rPort * cos(a);
            const py = rPort * sin(a);
            fCylinder(context, id + ("vent" ~ i), {
                "bottomCenter" : vector(px, py, zCylTop - 1.5 * millimeter),
                "topCenter"    : vector(px, py, zTop + 1.5 * millimeter),
                "radius"       : definition.ventDia / 2
            });
            cuts = append(cuts, qCreatedBy(id + ("vent" ~ i), EntityType.BODY));
        }

        opBoolean(context, id + "moldCut", {
            "operationType" : BooleanOperationType.SUBTRACTION,
            "targets" : moldSolid,
            "tools" : qUnion(cuts)
        });
        var finalSeg = qUnion([moldSolid, qCreatedBy(id + "moldCut", EntityType.BODY)]);

        const segName = "01_Molde_Espuma_" ~ round(360 / definition.numSegments) ~ "deg_x" ~ definition.numSegments;
        setProperty(context, {
            "entities" : finalSeg,
            "propertyType" : PropertyType.NAME,
            "value" : segName
        });
        setProperty(context, {
            "entities" : finalSeg,
            "propertyType" : PropertyType.APPEARANCE,
            "value" : color(0.16, 0.56, 0.88)
        });

        // 6. Optional full 360-deg assembly preview or flat print-plate orientation (det = +1)
        if (definition.showFullRingPreview)
        {
            var xforms = [];
            var instNames = [];
            for (var k = 1; k < definition.numSegments; k += 1)
            {
                xforms = append(xforms, rotationAround(zAxis, k * segAng));
                instNames = append(instNames, "seg" ~ k);
            }
            opPattern(context, id + "ringPat", {
                "entities" : finalSeg,
                "transforms" : xforms,
                "instanceNames" : instNames
            });
            var extraSegs = qCreatedBy(id + "ringPat", EntityType.BODY);
            setProperty(context, {
                "entities" : extraSegs,
                "propertyType" : PropertyType.NAME,
                "value" : "REF_Molde_Anel_Completo"
            });
            setProperty(context, {
                "entities" : extraSegs,
                "propertyType" : PropertyType.APPEARANCE,
                "value" : color(0.25, 0.65, 0.92, 0.65)
            });
        }
        else if (definition.printOrientation)
        {
            // Places Side A (theta = 0 deg) flat on Z_bed = 0 with det = +1 (0% supports)
            const xMinApprox = rLipTop * cos(segAng);
            const printCS = coordSystem(vector(xMinApprox, 0 * millimeter, zBot), vector(0, 0, 1), vector(0, 1, 0));
            opTransform(context, id + "placePrint", {
                "bodies" : finalSeg,
                "transform" : fromWorld(printCS)
            });
        }

        // Named Mate Connector at Buoy World Origin (0,0,0) for exact 1-click Fastened Mate in Assembly_Completa_V2
        var mcOriginCS = coordSystem(vector(0, 0, 0) * millimeter, vector(1, 0, 0), vector(0, 0, 1));
        if (!definition.showFullRingPreview && definition.printOrientation)
        {
            const xMinApprox = rLipTop * cos(segAng);
            const printCS = coordSystem(vector(xMinApprox, 0 * millimeter, zBot), vector(0, 0, 1), vector(0, 1, 0));
            mcOriginCS = fromWorld(printCS) * mcOriginCS;
        }
        opMateConnector(context, id + "mcBuoyOrigin", {
            "coordSystem" : mcOriginCS,
            "owner" : qNthElement(qBodyType(finalSeg, BodyType.SOLID), 0)
        });
        setProperty(context, {
            "entities" : qCreatedBy(id + "mcBuoyOrigin", EntityType.BODY),
            "propertyType" : PropertyType.NAME,
            "value" : "MC_Molde_Centro_Boia"
        });

        // 7. Optional reference buoy hull band (shows mating with R234 + R24/R15 fillets)
        if (definition.showRefBuoyRing)
        {
            var hullPts = [];
            // Bottom R24 fillet from Z=10 to Z=24
            const nArc = 10;
            for (var i = 0; i <= nArc; i += 1)
            {
                const a = (-35.0 + 35.0 * (i / nArc)) * degree;
                hullPts = append(hullPts, vector(210.0 + 24.0 * cos(a), 24.0 + 24.0 * sin(a)) * millimeter);
            }
            // Top R15 fillet from Z=111.8 to Z=124.4 (slope 32.7 deg)
            for (var i = 0; i <= nArc; i += 1)
            {
                const a = (57.3 * (i / nArc)) * degree;
                hullPts = append(hullPts, vector(219.0 + 15.0 * cos(a), 111.81 + 15.0 * sin(a)) * millimeter);
            }
            hullPts = append(hullPts, vector(210.0, 136.0) * millimeter);
            hullPts = append(hullPts, vector(210.0, 10.0) * millimeter);
            hullPts = append(hullPts, hullPts[0]);

            var skRef = newSketchOnPlane(context, id + "skRefBuoy", { "sketchPlane" : xzPlane });
            skPolyline(skRef, "buoyBand", { "points" : hullPts });
            skSolve(skRef);
            opRevolve(context, id + "revRefBuoy", {
                "entities" : qSketchRegion(id + "skRefBuoy"),
                "axis" : zAxis,
                "angleForward" : definition.showFullRingPreview ? (360 * degree) : segAng
            });
            opDeleteBodies(context, id + "delSkRefBuoy", {
                "entities" : qCreatedBy(id + "skRefBuoy", EntityType.BODY)
            });
            var refBody = qCreatedBy(id + "revRefBuoy", EntityType.BODY);
            if (!definition.showFullRingPreview && definition.printOrientation)
            {
                const xMinApprox = rLipTop * cos(segAng);
                const printCS = coordSystem(vector(xMinApprox, 0 * millimeter, zBot), vector(0, 0, 1), vector(0, 1, 0));
                opTransform(context, id + "placeRefPrint", {
                    "bodies" : refBody,
                    "transform" : fromWorld(printCS)
                });
            }
            setProperty(context, {
                "entities" : refBody,
                "propertyType" : PropertyType.NAME,
                "value" : "REF_Casco_Boia"
            });
            setProperty(context, {
                "entities" : refBody,
                "propertyType" : PropertyType.APPEARANCE,
                "value" : color(0.90, 0.45, 0.12, 0.55)
            });
        }
    });
