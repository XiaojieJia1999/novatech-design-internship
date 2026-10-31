#if UNITY_EDITOR
using UnityEngine;

public static partial class SetupEditableTeachingScreens
{
    private static BdHighlightPageSpec BuildBigDataOverviewDefinitionHighlights()
    {
        return BdP("bigdata_overview_definition",
            new[]
            {
                BdR("capacity", "Too much for one computer", "Card_0"),
                BdR("velocity", "Data arrives too quickly", "Card_1"),
                BdR("variety", "Data has different forms", "Card_2"),
                BdR("analytics", "Data analytics", "Card_3")
            },
            new[]
            {
                BdB(0, "capacity", "velocity", "variety"),
                BdB(1, "analytics")
            });
    }

    private static BdHighlightPageSpec BuildBigDataOverviewFiveVsHighlights()
    {
        return BdP("bigdata_overview_5vs",
            new[]
            {
                BdR("volume", "Volume", "prefix:Row_0_Cell_"),
                BdR("velocity", "Velocity", "prefix:Row_1_Cell_"),
                BdR("variety", "Variety", "prefix:Row_2_Cell_"),
                BdR("veracity", "Veracity", "prefix:Row_3_Cell_"),
                BdR("value", "Value", "prefix:Row_4_Cell_")
            },
            new[]
            {
                BdB(0, "volume"),
                BdB(1, "velocity"),
                BdB(2, "variety"),
                BdB(3, "veracity"),
                BdB(4, "value")
            });
    }

    private static BdHighlightPageSpec BuildBigDataClusterHighlights()
    {
        return BdP("bigdata_cluster_distribution",
            new[]
            {
                BdR("coordinator", "Coordinator", "Node_0"),
                BdR("worker_a", "Worker node A", "Node_1"),
                BdR("worker_b", "Worker node B", "Node_2"),
                BdR("worker_c", "Worker node C", "Node_3")
            },
            new[] { BdB(0, "coordinator", "worker_a", "worker_b", "worker_c") });
    }

    private static BdHighlightPageSpec BuildBigDataHdfsHighlights()
    {
        return BdP("bigdata_hdfs_blocks",
            new[]
            {
                BdR("block_a", "Distributed block A", "Node_1"),
                BdR("block_b", "Distributed block B", "Node_2"),
                BdR("replica", "Replicated block", "Node_3")
            },
            new[] { BdB(0, "block_a", "block_b", "replica") });
    }

    private static BdHighlightPageSpec BuildBigDataMapReduceHighlights()
    {
        return BdP("bigdata_mapreduce_flow",
            new[]
            {
                BdR("input", "Input partitions", "Stage_0"),
                BdR("map", "Map", "Stage_1"),
                BdR("shuffle", "Shuffle and sort", "Stage_2"),
                BdR("reduce", "Reduce", "Stage_3"),
                BdR("output", "Output", "Stage_4")
            },
            new[]
            {
                BdB(0, "map", "shuffle", "reduce"),
                BdB(1, "input", "map", "shuffle", "reduce", "output")
            });
    }

    private static BdHighlightPageSpec BuildBigDataSparkHighlights()
    {
        return BdP("bigdata_spark_iteration",
            new[]
            {
                BdR("storage", "Persistent storage", "PersistentStorage"),
                BdR("prepare", "Prepare data once", "PrepareOnce"),
                BdR("cache", "Cached partitions", "CachedPartitions"),
                BdR("repeat", "Repeated in-memory pass", "RepeatedPass"),
                BdR("stop", "Stop condition", "StopCondition"),
                BdR("result", "Saved result", "SavedResult"),
                BdR("loop", "Iteration continues", "NotConvergedLabel")
            },
            new[]
            {
                BdB(0, "storage", "prepare", "cache", "repeat"),
                BdB(1, "cache", "repeat", "stop", "result", "loop"),
                BdB(2, "cache")
            });
    }

    private static BdHighlightPageSpec BuildBigDataMapReduceSparkComparisonHighlights()
    {
        return BdP("bigdata_mapreduce_spark_comparison",
            new[]
            {
                BdR("storage_model", "Storage model", "prefix:Row_0_Cell_"),
                BdR("iteration", "Iteration", "prefix:Row_1_Cell_"),
                BdR("latency", "Latency", "prefix:Row_2_Cell_"),
                BdR("best_fit", "Best fit", "prefix:Row_3_Cell_")
            },
            new[]
            {
                BdB(0, "storage_model", "iteration", "latency"),
                BdB(1, "best_fit")
            });
    }

    private static BdHighlightPageSpec BuildBigDataSqlHighlights()
    {
        return BdP("bigdata_sql_tables",
            new[]
            {
                BdR("machines", "Machines table", "MachinesTable"),
                BdR("lines", "Production-lines table", "LinesTable"),
                BdR("foreign_key", "Foreign-key relationship", "ForeignKeyLabel"),
                BdR("join", "Join query", "JoinQuery"),
                BdR("result", "Query result", "QueryResult")
            },
            new[]
            {
                BdB(0, "machines", "lines"),
                BdB(1, "join"),
                BdB(2, "machines", "lines", "foreign_key", "join"),
                BdB(3, "join", "result")
            });
    }

    private static BdHighlightPageSpec BuildBigDataNoSqlHighlights()
    {
        return BdP("bigdata_nosql_families",
            new[]
            {
                BdR("key_value", "Key-value", "NoSqlFamily_0"),
                BdR("document", "Document", "NoSqlFamily_1"),
                BdR("wide_column", "Wide-column", "NoSqlFamily_2"),
                BdR("graph", "Graph", "NoSqlFamily_3")
            },
            new[]
            {
                BdB(0, "key_value", "document", "wide_column", "graph"),
                BdB(1, "key_value", "document"),
                BdB(2, "wide_column", "graph")
            });
    }

    private static BdHighlightPageSpec BuildBigDataSqlNoSqlComparisonHighlights()
    {
        return BdP("bigdata_sql_nosql_comparison",
            new[]
            {
                BdR("relational", "Relational database column",
                    "Header_1", "Row_0_Cell_1", "Row_1_Cell_1", "Row_2_Cell_1", "Row_3_Cell_1"),
                BdR("nosql", "NoSQL database column",
                    "Header_2", "Row_0_Cell_2", "Row_1_Cell_2", "Row_2_Cell_2", "Row_3_Cell_2")
            },
            new[] { BdB(0, "relational", "nosql") });
    }

    private static BdHighlightPageSpec BuildBigDataGraphModelHighlights()
    {
        return BdP("bigdata_graph_model",
            new[]
            {
                BdR("nodes", "Graph nodes", "GraphNode_0", "GraphNode_1", "GraphNode_2", "GraphNode_3"),
                BdR("relationships", "Directed relationships",
                    "RelationshipLabel_0", "RelationshipLabel_1", "RelationshipLabel_2",
                    "RelationshipLine_0", "RelationshipLine_1", "RelationshipLine_2",
                    "RelationshipDirection_0", "RelationshipDirection_1", "RelationshipDirection_2"),
                BdR("node_property", "Node properties", "GraphNode_0", "NodePropertyExplanation"),
                BdR("relationship_property", "Relationship properties",
                    "RelationshipLabel_0", "SuppliesRelationshipProperty", "RelationshipPropertyExplanation")
            },
            new[]
            {
                BdB(0, "nodes", "relationships"),
                BdB(1, "node_property", "relationship_property")
            });
    }

    private static BdHighlightPageSpec BuildBigDataGraphUseCaseHighlights()
    {
        return BdP("bigdata_graph_use_cases",
            new[]
            {
                BdR("graph_fit", "When a graph fits", "GraphFitQuestion"),
                BdR("impact_path", "Supplier impact path",
                    "ImpactNode_0", "ImpactNode_1", "ImpactNode_2",
                    "FeedsLabel_0", "FeedsLabel_1", "FeedsLine_0", "FeedsLine_1",
                    "FeedsDirection_0", "FeedsDirection_1"),
                BdR("traversal", "Traversal result", "TraversalResult"),
                BdR("other_examples", "Other graph use cases", "Footer"),
                BdR("no_graph", "When not to use a graph", "NoGraphQuestion")
            },
            new[]
            {
                BdB(0, "graph_fit"),
                BdB(1, "impact_path"),
                BdB(2, "other_examples"),
                BdB(3, "graph_fit", "impact_path"),
                BdB(4, "impact_path", "traversal"),
                BdB(5, "no_graph")
            });
    }

    private static BdHighlightPageSpec BuildBigDataPipelineQualityHighlights()
    {
        return BdP("bigdata_pipeline_quality",
            new[]
            {
                BdR("clean", "Clean and validate", "PipelineStage_1"),
                BdR("features", "Prepare features", "PipelineStage_2"),
                BdR("garbage", "Garbage in, garbage out", "GarbageInGarbageOut"),
                BdR("trusted", "Trusted dataset", "PipelineStage_3")
            },
            new[]
            {
                BdB(0, "clean", "features"),
                BdB(1, "features"),
                BdB(2, "garbage"),
                BdB(3, "trusted")
            });
    }

    private static BdHighlightPageSpec BuildBigDataPipelineModelingHighlights()
    {
        return BdP("bigdata_pipeline_modeling",
            new[]
            {
                BdR("split", "Split development data", "ModelingStage_4"),
                BdR("train", "Train candidates", "ModelingStage_5"),
                BdR("validate", "Validate and tune", "ModelingStage_6", "DevelopmentDataLoop"),
                BdR("test", "Final untouched test", "ModelingStage_7", "SeparateTestData")
            },
            new[]
            {
                BdB(0, "split"),
                BdB(1, "train"),
                BdB(2, "validate"),
                BdB(3, "test")
            });
    }

    private static BdHighlightPageSpec BuildBigDataPipelineDeployHighlights()
    {
        return BdP("bigdata_pipeline_deploy_monitor",
            new[]
            {
                BdR("deploy", "Deploy model", "DeployMonitorStage_0", "RedeployLabel"),
                BdR("predict", "Serve predictions", "DeployMonitorStage_1"),
                BdR("monitor", "Monitor, investigate, and retrain",
                    "DeployMonitorStage_2", "DeployMonitorStage_3", "DeployMonitorStage_4", "PerformanceDeclineLabel")
            },
            new[]
            {
                BdB(0, "deploy"),
                BdB(1, "predict"),
                BdB(2, "deploy", "monitor")
            });
    }

    private static BdHighlightPageSpec BuildBigDataTaskRegressionHighlights()
    {
        // Keep this source specification aligned with the author-edited Prefab.
        // The first line explains the input-to-number decision; the second explains supervision.
        return BdP("bigdata_task_regression",
            new[]
            {
                BdRS("input_visual", "Regression input features", "ModelVisual",
                    new Vector2(0.015f, 0.06f), new Vector2(0.33f, 0.94f)),
                BdRS("output_visual", "Regression numeric output", "ModelVisual",
                    new Vector2(0.68f, 0.06f), new Vector2(0.985f, 0.94f)),
                BdR("output_problem", "Continuous output and problem", "Characteristic_0", "Characteristic_1"),
                BdR("supervised_target", "Supervised numeric target", "Characteristic_2", "Characteristic_3")
            },
            new[]
            {
                BdB(0, "input_visual", "output_visual", "output_problem"),
                BdB(1, "supervised_target")
            });
    }

    private static BdHighlightPageSpec BuildBigDataTaskClassificationHighlights()
    {
        return BdP("bigdata_task_classification",
            new[]
            {
                BdRS("input_visual", "Classification input features", "ModelVisual",
                    new Vector2(0.015f, 0.06f), new Vector2(0.33f, 0.94f)),
                BdRS("model_visual", "Classification model", "ModelVisual",
                    new Vector2(0.34f, 0.06f), new Vector2(0.67f, 0.94f)),
                BdRS("output_visual", "Classification known-label output", "ModelVisual",
                    new Vector2(0.68f, 0.06f), new Vector2(0.985f, 0.94f)),
                BdR("output_problem", "Known-category output", "Characteristic_0", "Characteristic_1"),
                BdR("training_labels", "Supervised labels", "Characteristic_2", "Characteristic_3")
            },
            new[]
            {
                BdB(0, "input_visual", "model_visual", "output_problem"),
                BdB(1, "model_visual", "training_labels"),
                BdB(2, "output_visual")
            });
    }

    private static BdHighlightPageSpec BuildBigDataTaskClusteringHighlights()
    {
        return BdP("bigdata_task_clustering",
            new[]
            {
                BdRS("input_visual", "Unlabeled feature records", "ModelVisual",
                    new Vector2(0.015f, 0.06f), new Vector2(0.33f, 0.94f)),
                BdRS("output_visual", "Discovered group output", "ModelVisual",
                    new Vector2(0.68f, 0.06f), new Vector2(0.985f, 0.94f)),
                BdR("groups_problem", "Discovered groups and problem", "Characteristic_0", "Characteristic_1"),
                BdR("unlabeled_learning", "Unsupervised learning", "Characteristic_2", "Characteristic_3"),
                BdR("human_review", "Human interpretation", "Characteristic_4")
            },
            new[]
            {
                BdB(0, "input_visual", "output_visual", "groups_problem"),
                BdB(1, "human_review", "unlabeled_learning")
            });
    }

    private static BdHighlightPageSpec BuildBigDataTaskComparisonHighlights()
    {
        return BdP("bigdata_task_comparison",
            new[]
            {
                BdR("output", "Output comparison",
                    "Row_0_Cell_0", "Row_0_Cell_1", "Row_0_Cell_2", "Row_0_Cell_3"),
                BdR("problem", "Problem comparison",
                    "Row_1_Cell_0", "Row_1_Cell_1", "Row_1_Cell_2", "Row_1_Cell_3"),
                BdR("labels", "Label requirement comparison",
                    "Row_2_Cell_0", "Row_2_Cell_1", "Row_2_Cell_2", "Row_2_Cell_3"),
                BdR("learning", "Learning-type comparison",
                    "Row_3_Cell_0", "Row_3_Cell_1", "Row_3_Cell_2", "Row_3_Cell_3"),
                BdR("examples", "Example comparison",
                    "Row_4_Cell_0", "Row_4_Cell_1", "Row_4_Cell_2", "Row_4_Cell_3")
            },
            new[]
            {
                BdB(0, "output"),
                BdB(1, "problem"),
                BdB(2, "labels"),
                BdB(3, "learning"),
                BdB(4, "examples")
            });
    }

    private static BdHighlightPageSpec BuildBigDataLinearRegressionHighlights()
    {
        return BdP("bigdata_regression_linear",
            new[]
            {
                BdR("fit_chart", "Fitted line and residuals", "Chart"),
                BdR("fit_notes", "Linear-regression interpretation", "Notes")
            },
            new[]
            {
                BdB(0, "fit_chart", "fit_notes"),
                BdB(1, "fit_chart", "fit_notes")
            });
    }

    private static BdHighlightPageSpec BuildBigDataForestHighlights()
    {
        return BdP("bigdata_regression_forest",
            new[]
            {
                BdR("input", "Same input record", "SameInputRecord"),
                BdR("trees", "Different decision trees", "TreeCard_0", "TreeCard_1", "TreeCard_2"),
                BdR("average", "Average prediction", "AverageEquation", "AggregateCard")
            },
            new[]
            {
                BdB(0, "input", "trees"),
                BdB(1, "trees", "average")
            });
    }

    private static BdHighlightPageSpec BuildBigDataXgBoostHighlights()
    {
        return BdP("bigdata_regression_xgboost",
            new[]
            {
                BdR("initial", "Initial prediction", "BoostingStage_0"),
                BdR("residuals", "Residual errors", "BoostingStage_1"),
                BdR("correction", "Correction tree", "BoostingStage_2"),
                BdR("updated", "Updated prediction", "BoostingStage_3")
            },
            new[] { BdB(0, "initial", "residuals", "correction", "updated") });
    }

    private static BdHighlightPageSpec BuildBigDataRegressionMetricHighlights()
    {
        return BdP("bigdata_regression_metrics",
            new[]
            {
                BdRS("mae", "Mean absolute error", "RegressionFormulaImage", new Vector2(0f, 0.67f), Vector2.one),
                BdRS("rmse", "Root mean squared error", "RegressionFormulaImage", new Vector2(0f, 0.33f), new Vector2(1f, 0.67f)),
                BdRS("r_squared", "R-squared", "RegressionFormulaImage", Vector2.zero, new Vector2(1f, 0.33f))
            },
            new[]
            {
                BdB(0, "mae", "rmse", "r_squared"),
                BdB(1, "mae", "rmse"),
                BdB(2, "mae", "rmse", "r_squared")
            });
    }

    private static BdHighlightPageSpec BuildBigDataLogisticHighlights()
    {
        return BdP("bigdata_classification_logistic",
            new[]
            {
                BdR("probability_curve", "Probability curve", "Chart", "ProbabilityPoint"),
                BdR("threshold", "Decision threshold", "ThresholdLabel"),
                BdR("summary", "Logistic-classification meaning", "LogisticSummary", "Notes")
            },
            new[] { BdB(0, "probability_curve", "threshold", "summary") });
    }

    private static BdHighlightPageSpec BuildBigDataClassificationTreeHighlights()
    {
        return BdP("bigdata_classification_trees",
            new[]
            {
                BdR("explainability", "Tree explainability", "prefix:Row_1_Cell_")
            },
            new[] { BdB(0, "explainability") });
    }

    private static BdHighlightPageSpec BuildBigDataClassificationMetricHighlights()
    {
        return BdP("bigdata_classification_metrics",
            new[]
            {
                BdR("confusion_matrix", "Confusion matrix",
                    "OutcomeCell_0", "OutcomeCell_1", "OutcomeCell_2", "OutcomeCell_3", "ActualAxis", "PredictedAxis"),
                BdR("precision", "Precision formula", "PrecisionFormula"),
                BdR("recall", "Recall formula", "RecallFormula"),
                BdR("f1", "F1 formula", "F1Formula")
            },
            new[]
            {
                BdB(0, "confusion_matrix"),
                BdB(1, "confusion_matrix"),
                BdB(2, "precision"),
                BdB(3, "recall"),
                BdB(4, "f1"),
                BdB(5, "f1"),
                BdB(6, "f1"),
                BdB(7, "f1"),
                BdB(8, "confusion_matrix", "precision", "recall", "f1")
            });
    }

    private static BdHighlightPageSpec BuildBigDataImbalanceHighlights()
    {
        return BdP("bigdata_classification_imbalance",
            new[]
            {
                BdR("imbalance_chart", "Class-imbalance chart", "Chart"),
                BdR("imbalance_notes", "Imbalance consequences", "Notes")
            },
            new[] { BdB(0, "imbalance_chart", "imbalance_notes") });
    }

    private static BdHighlightPageSpec BuildBigDataKMeansStepHighlights()
    {
        return BdP("bigdata_kmeans_steps",
            new[]
            {
                BdR("kmeans_plot", "K-means assignments and centroids", "Plot"),
                BdR("initial", "Initial centroids", "Legend_0"),
                BdR("assign", "Assign records", "Legend_1"),
                BdR("update", "Update centroids", "Legend_2"),
                BdR("repeat", "Repeat until stable", "Legend_3")
            },
            new[]
            {
                BdB(0, "kmeans_plot", "initial", "assign", "update", "repeat"),
                BdB(1, "repeat")
            });
    }

    private static BdHighlightPageSpec BuildBigDataScalingHighlights()
    {
        return BdP("bigdata_kmeans_scaling",
            new[]
            {
                BdR("raw", "Unscaled features", "prefix:Row_0_Cell_"),
                BdR("scaled", "Scaled features", "prefix:Row_1_Cell_"),
                BdR("distance", "Distance consequence", "prefix:Row_2_Cell_")
            },
            new[]
            {
                BdB(0, "raw", "scaled", "distance"),
                BdB(1, "raw", "scaled")
            });
    }

    private static BdHighlightPageSpec BuildBigDataElbowHighlights()
    {
        return BdP("bigdata_kmeans_elbow",
            new[]
            {
                BdR("elbow_chart", "Within-cluster error curve", "Chart"),
                BdR("elbow_note", "Elbow interpretation", "Notes")
            },
            new[]
            {
                BdB(0, "elbow_chart"),
                BdB(1, "elbow_chart", "elbow_note")
            });
    }

    private static BdHighlightPageSpec BuildBigDataClusterInterpretationHighlights()
    {
        return BdP("bigdata_kmeans_interpretation",
            new[]
            {
                BdR("cluster_plot", "Cluster plot", "Plot"),
                BdR("cluster_profile", "Interpreted cluster profile", "Legend", "Legend_2")
            },
            new[] { BdB(0, "cluster_plot", "cluster_profile") });
    }

    private static BdHighlightPageSpec BuildBigDataHonestEvaluationHighlights()
    {
        return BdP("bigdata_evaluation_honest",
            new[]
            {
                BdR("split", "Split data", "HonestStage_0"),
                BdR("develop", "Develop on training data", "HonestStage_1"),
                BdR("validate", "Tune on validation data", "HonestStage_2"),
                BdR("forbidden", "No test feedback",
                    "ForbiddenFeedback", "ForbiddenFeedbackLine", "ForbiddenFeedbackArrow", "LockBeforeTest"),
                BdR("test", "Final test once", "HonestStage_3")
            },
            new[]
            {
                BdB(0, "split"),
                BdB(1, "develop"),
                BdB(2, "validate", "forbidden"),
                BdB(3, "forbidden"),
                BdB(4, "test")
            });
    }

    private static BdHighlightPageSpec BuildBigDataOverfittingHighlights()
    {
        return BdP("bigdata_evaluation_overfitting",
            new[]
            {
                BdR("overfitting_chart", "Training and validation performance", "Chart"),
                BdR("controls", "Overfitting controls", "Footer")
            },
            new[] { BdB(0, "overfitting_chart", "controls") });
    }

    private static BdHighlightPageSpec BuildBigDataMetricSelectionHighlights()
    {
        return BdP("bigdata_evaluation_metric_selection",
            new[]
            {
                BdR("regression", "Regression metrics", "prefix:Row_0_Cell_"),
                BdR("classification", "Classification metrics", "prefix:Row_1_Cell_"),
                BdR("clustering", "Clustering metrics", "prefix:Row_2_Cell_")
            },
            new[] { BdB(0, "regression", "classification", "clustering") });
    }

    private static BdHighlightPageSpec BuildBigDataMeasurableRequirementHighlights()
    {
        return BdP("bigdata_requirements_measurable",
            new[]
            {
                BdR("latency", "Latency requirement", "prefix:RequirementRow_0_Cell_"),
                BdR("throughput", "Throughput requirement", "prefix:RequirementRow_1_Cell_"),
                BdR("quality", "Model-quality requirement", "prefix:RequirementRow_2_Cell_"),
                BdR("reliability", "Reliability requirement", "prefix:RequirementRow_3_Cell_"),
                BdR("cost", "Cost requirement", "prefix:RequirementRow_4_Cell_")
            },
            new[]
            {
                BdB(0, "latency"),
                BdB(1, "throughput"),
                BdB(2, "quality"),
                BdB(3, "reliability"),
                BdB(4, "cost")
            });
    }

    private static BdHighlightPageSpec BuildBigDataToolSelectionHighlights()
    {
        return BdP("bigdata_requirements_tool_selection",
            new[]
            {
                BdR("storage", "Storage choice", "prefix:Row_0_Cell_"),
                BdR("processing", "Processing choice", "prefix:Row_1_Cell_"),
                BdR("database", "Database choice", "prefix:Row_2_Cell_"),
                BdR("model", "Model choice", "prefix:Row_3_Cell_"),
                BdR("evaluation", "Evaluation choice", "prefix:Row_4_Cell_"),
                BdR("deployment", "Deployment choice", "prefix:Row_5_Cell_")
            },
            new[]
            {
                BdB(0, "storage"),
                BdB(1, "processing"),
                BdB(2, "database"),
                BdB(3, "model", "evaluation", "deployment")
            });
    }

    private static BdHighlightPageSpec BuildBigDataFinalArchitectureHighlights()
    {
        return BdP("bigdata_system_final_intro",
            new[]
            {
                BdR("sources", "Data sources", "ArchitectureStage_0"),
                BdR("ingest", "Ingestion", "ArchitectureStage_1"),
                BdR("storage", "Storage", "ArchitectureStage_2"),
                BdR("processing", "Processing", "ArchitectureStage_3"),
                BdR("analytics", "Analytics", "ArchitectureStage_4"),
                BdR("action", "Decision and action", "ArchitectureStage_5")
            },
            new[] { BdB(0, "sources", "ingest", "storage", "processing", "analytics", "action") });
    }
}
#endif
