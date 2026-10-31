#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static partial class SetupEditableTeachingScreens
{
    private const string Level5BigDataFolder = RootPrefabFolder + "/level5/bigdata";
    private const string Level5BigDataVisualFolder = Level5BigDataFolder + "/visuals";
    private const int ExpectedBigDataScreenCount = 37;
    private const float BigDataMinimumFontSize = 30f;

    private static readonly string[] BigDataConceptImageStepIds =
    {
        "bigdata_regression_metrics",
    };

    private static readonly string[] BigDataEditableConceptStepIds =
    {
        "bigdata_mapreduce_flow",
        "bigdata_spark_iteration",
        "bigdata_pipeline_quality",
        "bigdata_pipeline_modeling",
        "bigdata_pipeline_deploy_monitor",
        "bigdata_task_classification",
        "bigdata_regression_forest",
        "bigdata_regression_xgboost",
        "bigdata_kmeans_steps",
        "bigdata_evaluation_honest",
        "bigdata_system_final_intro",
        "bigdata_nosql_families",
        "bigdata_graph_model",
        "bigdata_graph_use_cases",
    };

    private static readonly Color BdCyan = new Color(0.10f, 0.70f, 0.86f, 1f);
    private static readonly Color BdBlue = new Color(0.20f, 0.43f, 0.78f, 1f);
    private static readonly Color BdGreen = new Color(0.18f, 0.68f, 0.43f, 1f);
    private static readonly Color BdOrange = new Color(0.92f, 0.52f, 0.15f, 1f);
    private static readonly Color BdPurple = new Color(0.50f, 0.37f, 0.78f, 1f);
    private static readonly Color BdRed = new Color(0.84f, 0.28f, 0.28f, 1f);
    private static readonly Color BdYellow = new Color(0.95f, 0.76f, 0.18f, 1f);
    private static readonly Color BdPanel = new Color(0.055f, 0.075f, 0.10f, 0.98f);
    private static readonly Color BdPanelLight = new Color(0.085f, 0.115f, 0.15f, 0.98f);

    private enum BdLayout
    {
        Cards,
        Flow,
        Comparison,
        Network,
        DataTable,
        Scatter,
        Chart,
        Matrix,
        TreeEnsemble,
        Requirement,
        Architecture
    }

    private sealed class BdItem
    {
        public string title;
        public string detail;
        public Color accent;
    }

    private sealed class BdScreen
    {
        public string stepId;
        public string folder;
        public string title;
        public string subtitle;
        public BdLayout layout;
        public string[] headers;
        public BdItem[] items;
        public string footer;
    }

    private static BdItem Bdi(string title, string detail, Color accent)
    {
        return new BdItem { title = title, detail = detail, accent = accent };
    }

    private static BdScreen Bds(string stepId, string folder, string title, string subtitle, BdLayout layout, string footer, params BdItem[] items)
    {
        return new BdScreen
        {
            stepId = stepId,
            folder = folder,
            title = title,
            subtitle = subtitle,
            layout = layout,
            footer = footer,
            items = items,
            headers = Array.Empty<string>()
        };
    }

    private static BdScreen Bdt(string stepId, string folder, string title, string subtitle, string footer, string[] headers, params BdItem[] rows)
    {
        BdScreen screen = Bds(stepId, folder, title, subtitle, BdLayout.Comparison, footer, rows);
        screen.headers = headers;
        return screen;
    }

    private static readonly BdScreen[] BigDataScreens =
    {
        Bds("bigdata_overview_definition", "overview", "Big Data is a challenge; data analytics turns records into evidence",
            "The first three cards explain why ordinary tools stop being practical. The fourth explains what data analytics does with usable records.", BdLayout.Cards,
            "Big Data is defined by a storage, processing, integration, or trust problem—not by one universal file-size threshold.",
            Bdi("Too much for one computer", "One computer cannot store or process the records before the deadline. Divide storage or computation across several machines.", BdBlue),
            Bdi("Data arrives too quickly", "Records arrive faster than the system can ingest and analyze them. Streaming or parallel ingest prevents a growing backlog.", BdOrange),
            Bdi("Data has different forms", "Tables, logs, text, and images use different fields, units, and timestamps. Integration and quality rules make them consistent.", BdPurple),
            Bdi("Data analytics", "Data analytics summarizes, compares, predicts, or groups cleaned records. Its result is evidence for a business or engineering decision.", BdGreen)),

        Bds("bigdata_overview_5vs", "overview", "The five Vs explain what makes a data problem difficult or useful",
            "Each row gives the definition, a factory example, and the reason that dimension matters.", BdLayout.Cards,
            "Volume, Velocity, and Variety describe the data pressure. Veracity asks whether the evidence is trustworthy; Value asks whether anyone can use it.",
            Bdi("1  Volume", "Amount of data and growth.||Years of sensor records need terabytes.||One computer may exceed capacity.", BdBlue),
            Bdi("2  Velocity", "Arrival and required response speed.||Thousands of events arrive per second.||Backlogs make alerts arrive too late.", BdOrange),
            Bdi("3  Variety", "Mix of data formats.||Tables, logs, text, and images.||Mismatched fields or units block analysis.", BdPurple),
            Bdi("4  Veracity", "Accuracy and trustworthiness.||Missing, duplicate, or invalid records.||Bad records create wrong conclusions.", BdRed),
            Bdi("5  Value", "Useful decision or action.||Failure prediction schedules maintenance.||Unused results waste processing.", BdGreen)),

        Bds("bigdata_cluster_distribution", "distributed_processing", "Distribute capacity and work across a cluster",
            "Partition the dataset and schedule independent work on several machines instead of relying on one computer.", BdLayout.Network,
            "A cluster coordinates partitions and results; it does not require every node to hold one full copy of all data.",
            Bdi("Coordinator", "Assign each partition\nSchedule its task\nCombine results", BdPurple),
            Bdi("Worker node A", "Partition 1: stored\nRecords: processed\nPartial result: returned", BdCyan),
            Bdi("Worker node B", "Partition 2: stored\nRecords: processed\nPartial result: returned", BdGreen),
            Bdi("Worker node C", "Partition 3: stored\nRecords: processed\nPartial result: returned", BdOrange)),

        Bds("bigdata_hdfs_blocks", "distributed_processing", "Hadoop Distributed File System: blocks and replicas",
            "A large file becomes numbered blocks distributed across nodes; selected replicas survive a node failure.", BdLayout.Network,
            "Distribution provides scale. Replication provides fault tolerance.",
            Bdi("Large file", "Block 1 | Block 2\nBlock 3 | Block 4", BdBlue),
            Bdi("Storage node A", "Blocks 1 and 3\nreplica of Block 4", BdCyan),
            Bdi("Storage node B", "Blocks 2 and 4\nreplica of Block 1", BdGreen),
            Bdi("Storage node C", "Block 3\nreplica of Block 2", BdOrange)),

        Bds("bigdata_mapreduce_flow", "distributed_processing", "MapReduce: local work, then combined results",
            "Each Map task processes a partition; Shuffle groups matching keys; Reduce combines the intermediate values.", BdLayout.Flow,
            "Map in parallel -> Shuffle by key -> Reduce to the requested output.",
            Bdi("1  Input partitions", "1: motor hot\n2: motor stopped\n3: pump hot", BdBlue),
            Bdi("2  Map", "Tokenize locally.\nEach word -> (word, 1).", BdCyan),
            Bdi("3  Shuffle", "motor -> [1,1]\nhot -> [1,1]\nstopped -> [1]\npump -> [1]", BdPurple),
            Bdi("4  Reduce", "motor: 2\nhot: 2\nstopped: 1\npump: 1", BdOrange),
            Bdi("5  Output", "motor  2\nhot  2\nstopped  1\npump  1", BdGreen)),

        Bds("bigdata_spark_iteration", "distributed_processing", "Apache Spark processing engine: reuse prepared data",
            "Apache Spark reads data from persistent storage, processes it across a cluster, and can cache prepared partitions for repeated computations.", BdLayout.Flow,
            "Apache Spark is a processing engine, not the persistent storage layer. Caching helps some iterative workloads but does not guarantee every job is faster.",
            Bdi("1  Persistent storage input", "Hadoop blocks 1 to 3\n1.5 million rows", BdBlue),
            Bdi("2  Prepare once", "Parse + filter\nNormalize + features", BdCyan),
            Bdi("3  Cached partitions", "Reuse in memory\nSpill to disk if needed", BdPurple),
            Bdi("4  Iteration pass", "Pass 1: loss 0.42\nPass 2: loss 0.25\nPass 3: loss 0.18", BdOrange),
            Bdi("5  Final result", "Stop condition met:\nmodel version 3, loss 0.18", BdGreen)),

        Bdt("bigdata_mapreduce_spark_comparison", "distributed_processing", "MapReduce model and Apache Spark engine both process distributed data",
            "They serve the same broad processing role, but they are not the same kind of component: MapReduce is a staged processing model; Apache Spark is a general processing engine.",
            "Both can read the same persistent storage. Choose from the workload; neither one replaces the Hadoop Distributed File System.",
            new[] { "Question", "MapReduce model", "Apache Spark engine" },
            Bdi("What is it?", "A distributed model with Map, Shuffle, and Reduce stages.||A distributed engine that runs a task graph and supports several workloads.", BdCyan),
            Bdi("Between steps", "Intermediate results are commonly written to storage between jobs.||Reusable partitions can remain cached in memory and spill to disk when needed.", BdPurple),
            Bdi("Good fit", "Large batch transformations and aggregations.||Iterative analytics, interactive queries, streaming, and machine-learning pipelines.", BdOrange),
            Bdi("Storage role", "Reads persistent data; it is not the storage system.||Reads persistent data; it is not the storage system.", BdGreen)),

        Bds("bigdata_sql_tables", "databases", "Relational databases and Structured Query Language",
            "A relational database stores structured records in related tables. Structured Query Language is the language used to define, query, and update those tables.", BdLayout.DataTable,
            "A schema defines each column. A primary key identifies one row; a foreign key refers to another table; a join follows that relationship.",
            Bdi("Machines", "machine_identifier (primary key)||type||line_identifier (foreign key)", BdBlue),
            Bdi("Lines", "line_identifier (primary key)||area", BdCyan),
            Bdi("Relationship", "Machines.line_identifier -> Lines.line_identifier", BdGreen),
            Bdi("Joined result", "M-17||Press||Packaging", BdOrange)),

        Bds("bigdata_nosql_families", "databases", "Four NoSQL models answer four different questions",
            "NoSQL is an umbrella term, not one model. Start with the access pattern, then choose the stored shape that makes that question direct.", BdLayout.Cards,
            "Exact key -> Key-value  |  Query nested fields -> Document  |  Partition-key range reads -> Column-family  |  Multi-hop paths -> Graph",
            Bdi("Key-value", "EXAMPLE TECHNOLOGY: Redis\nWHOLE VALUE: machine:M17:status -> RUNNING\nBEST QUESTION: given the exact key, what is the complete value?", BdCyan),
            Bdi("Document", "EXAMPLE TECHNOLOGY: MongoDB\nNESTED RECORD: machine, sensors, maintenance[]\nBEST QUESTION: which records match an internal field?", BdGreen),
            Bdi("Column-family", "EXAMPLE TECHNOLOGY: Cassandra\nPARTITIONED WIDE ROW: machine + day, then selected telemetry columns\nBEST QUESTION: which measurements fall in this keyed time range?", BdOrange),
            Bdi("Graph", "EXAMPLE TECHNOLOGY: Neo4j\nCONNECTED SHAPE: supplier -> part -> batch -> machine\nBEST QUESTION: which nodes are reached through several relationships?", BdPurple)),

        Bdt("bigdata_sql_nosql_comparison", "databases", "Relational and NoSQL databases organize and query data differently",
            "A relational database is one defined table-based model. NoSQL is an umbrella for key-value, document, column-family, and graph models.",
            "The categories can coexist in one system. Choose by structure, query, relationship, transaction, and scale requirements.",
            new[] { "Question", "Relational database", "NoSQL database family" },
            Bdi("How is data stored?", "Related tables with declared columns, keys, and schema.||Key-value, document, column-family, or graph structures.", BdBlue),
            Bdi("How is it queried?", "Structured Query Language supports exact queries, joins, and transactions.||Each family uses access patterns suited to its data model.", BdCyan),
            Bdi("How are links handled?", "Foreign keys and joins connect related table rows.||Graph stores links directly; other families optimize other lookups.", BdPurple),
            Bdi("When is it a fit?", "Stable structure, relational rules, and exact repeatable queries.||Flexible records, specialized access, relationship traversal, or a scale pattern.", BdOrange)),

        Bds("bigdata_graph_model", "graph_databases", "Graph model: nodes, directed relationships, and two kinds of properties",
            "A relationship has a name and direction. A property can belong either to a node or to the relationship that connects two nodes.", BdLayout.Network,
            "Supplier -[SUPPLIES {quantity: 120}]-> Part: SUPPLIES is the directed relationship; quantity describes that specific connection.",
            Bdi("Supplier", "name =\nAtlas Co.", BdCyan),
            Bdi("Part", "number = P-42", BdGreen),
            Bdi("Batch", "date =\n25 Jul 2026", BdOrange),
            Bdi("Machine", "status =\nrunning", BdPurple)),

        Bds("bigdata_graph_use_cases", "graph_databases", "Graph databases fit connected-path questions",
            "Following stored relationships makes multi-step traversal direct; relational tables may require many joins.", BdLayout.Network,
            "Recommendations • fraud rings • social networks • dependency tracing • fault propagation",
            Bdi("Pump A", "status: failed\nstart here", BdRed),
            Bdi("Station B", "downstream\nmay be affected", BdOrange),
            Bdi("Station C", "via Station B\nmay be affected", BdYellow),
            Bdi("Traversal result", "Station B and Station C may be affected.", BdCyan)),

        Bds("bigdata_pipeline_quality", "analytics_pipeline", "Stages 1-3: collect, clean, then store the data",
            "Cleaning corrects errors, handles missing values, and investigates outliers with clear rules.", BdLayout.DataTable,
            "Only clean data moves to a database or data lake, ready for exploration.",
            Bdi("1  COLLECT", "Machine readings\nError present\nMissing value\nPossible outlier", BdBlue),
            Bdi("2  CLEAN", "Correct errors\nHandle missing values\nInvestigate outliers", BdOrange),
            Bdi("3  STORE", "Clean records\nDatabase or data lake\nReady for exploration", BdGreen)),

        Bds("bigdata_pipeline_modeling", "analytics_pipeline", "Stages 4-7: explore, engineer, train, then evaluate",
            "Development data supports learning; the finalized model is checked on separate unseen test data.", BdLayout.Flow,
            "Explore -> engineer features -> train and improve -> evaluate the finalized model.",
            Bdi("4  EXPLORE", "Find patterns and relationships\nCheck remaining quality problems", BdCyan),
            Bdi("5  ENGINEER FEATURES", "Combine measurements\nCalculate change over time", BdPurple),
            Bdi("6  TRAIN + IMPROVE", "Use development data\nFit and improve the model", BdOrange),
            Bdi("7  EVALUATE", "Use the finalized model\nSeparate unseen test data", BdGreen)),

        Bds("bigdata_pipeline_deploy_monitor", "analytics_pipeline", "Stages 8-9: deploy the model and monitor it",
            "Live data and operating conditions can change, so deployment starts a feedback loop.", BdLayout.Flow,
            "Collect -> clean -> store -> explore -> engineer features -> train -> evaluate -> deploy -> monitor.",
            Bdi("8  DEPLOY", "Make the finalized model available\nfor predictions or decisions", BdCyan),
            Bdi("9  MONITOR", "Incoming data\nModel performance\nChanging conditions", BdGreen),
            Bdi("INVESTIGATE", "Performance declined\nFind the cause", BdRed),
            Bdi("UPDATE", "Update the data or model\nbased on the cause", BdOrange),
            Bdi("EVALUATE AGAIN", "Separate test data\nPass before redeploy", BdPurple)),

        Bds("bigdata_task_regression", "analytics_tasks", "REGRESSION -> predict a NUMBER",
            "Use regression when the problem asks for a continuous quantity or measurement.", BdLayout.Scatter,
            "SUPERVISED: labeled training rows provide the correct numeric target.",
            Bdi("OUTPUT", "Continuous NUMBER", BdGreen),
            Bdi("SOLVES", "Estimate a quantity", BdOrange),
            Bdi("LEARNING", "SUPERVISED", BdCyan),
            Bdi("TARGET", "Numeric value per row", BdPurple),
            Bdi("EXAMPLE", "Predict packet weight", BdBlue)),

        Bds("bigdata_task_classification", "analytics_tasks", "CLASSIFICATION -> predict a LABEL / CATEGORY",
            "Use classification when the problem asks which known category a new record belongs to.", BdLayout.Matrix,
            "SUPERVISED: labeled examples define the known classes; inference returns one of those classes.",
            Bdi("OUTPUT", "Known LABEL / CATEGORY", BdGreen),
            Bdi("SOLVES", "Assign a known class", BdOrange),
            Bdi("LEARNING", "SUPERVISED", BdCyan),
            Bdi("TARGET", "Class label per row", BdPurple),
            Bdi("EXAMPLE", "Predict Normal / Failure", BdBlue)),

        Bds("bigdata_task_clustering", "analytics_tasks", "CLUSTERING -> find GROUPS with no labels",
            "Use clustering when no target labels exist and the problem asks for hidden groups or structure.", BdLayout.Scatter,
            "UNSUPERVISED: discovered groups are patterns for people to investigate and interpret.",
            Bdi("OUTPUT", "Discovered GROUPS", BdPurple),
            Bdi("SOLVES", "Find hidden structure", BdOrange),
            Bdi("LEARNING", "UNSUPERVISED", BdCyan),
            Bdi("TARGET", "None; features only", BdBlue),
            Bdi("REVIEW", "Humans interpret groups", BdGreen)),

        Bdt("bigdata_task_comparison", "analytics_tasks", "Compare model types by OUTPUT and LABELS",
            "Start from the problem: predict a number, choose a known category, or discover unknown groups.",
            "Regression + classification are SUPERVISED; clustering is UNSUPERVISED.",
            new[] { "Question", "Regression", "Classification", "Clustering" },
            Bdi("OUTPUT", "Continuous NUMBER||Known LABEL / CATEGORY||Discovered GROUPS", BdGreen),
            Bdi("USE WHEN", "Estimate a quantity||Assign a known class||Find hidden structure", BdOrange),
            Bdi("LABELS NEEDED", "Yes: numeric target||Yes: class label||No target label", BdPurple),
            Bdi("LEARNING", "SUPERVISED||SUPERVISED||UNSUPERVISED", BdCyan),
            Bdi("EXAMPLE", "Predict packet weight||Predict Normal / Failure||Group operating modes", BdBlue)),

        Bds("bigdata_regression_linear", "regression_models", "Linear Regression: fit an explainable relationship",
            "A fitted line minimizes prediction error under a linear-model assumption.", BdLayout.Chart,
            "Residual = observed value - predicted value. Coefficients describe the fitted linear relationship.",
            Bdi("Model", "Energy = intercept + slope × motor speed", BdCyan),
            Bdi("Strength", "Each coefficient explains one effect", BdGreen),
            Bdi("Limit", "Straight lines miss curved patterns", BdOrange)),

        Bds("bigdata_regression_forest", "regression_models", "Random Forest Regression: aggregate varied trees",
            "Each tree is trained on a bootstrap sample with random feature choices; the same new record is sent through every tree.", BdLayout.TreeEnsemble,
            "Regression averages independent numeric tree outputs; classification would aggregate class votes or probabilities.",
            Bdi("Tree A", "Sample A\nPredicts 498 grams", BdCyan),
            Bdi("Tree B", "Sample B\nPredicts 505 grams", BdGreen),
            Bdi("Tree C", "Sample C\nPredicts 502 grams", BdOrange),
            Bdi("Final prediction", "Arithmetic mean of three trees\n501.7 grams", BdPurple)),

        Bds("bigdata_regression_xgboost", "regression_models", "Extreme Gradient Boosting: correct errors sequentially",
            "Each added tree is trained to improve the prediction made by the current ensemble.", BdLayout.Flow,
            "Boosting can be accurate on tabular data, but tuning and overfitting still matter.",
            Bdi("1  Initial prediction", "Target: 500 grams\nstart: 480 grams\nremaining error: +20 grams", BdBlue),
            Bdi("2  First tree", "Learn a +12 gram correction\nnew prediction: 492 grams\nremaining error: +8 grams", BdRed),
            Bdi("3  Later trees", "Second tree adds 5 grams -> 497\nthird tree adds 2 grams -> 499", BdOrange),
            Bdi("4  Updated ensemble", "Add all corrections\nfinal prediction: 499 grams\nremaining error: 1 gram", BdGreen)),

        Bdt("bigdata_regression_metrics", "regression_models", "Regression metrics answer different error questions",
            "Let yᵢ be the observed value, ŷᵢ the prediction, ȳ the observed mean, and n the number of records.",
            "Mean absolute error and root mean squared error use the target unit. The coefficient of determination is unitless and is not percentage accuracy.",
            new[] { "Metric", "Formula", "Interpretation" },
            Bdi("Mean absolute error", "(1/n) Σᵢ₌₁ⁿ ∣yᵢ − ŷᵢ∣||Average absolute miss; same unit as target", BdCyan),
            Bdi("Root mean squared error", "√[(1/n) Σᵢ₌₁ⁿ (yᵢ − ŷᵢ)²]||Large misses receive more weight; same unit as target", BdOrange),
            Bdi("Coefficient of determination", "1 − [Σᵢ₌₁ⁿ (yᵢ − ŷᵢ)² / Σᵢ₌₁ⁿ (yᵢ − ȳ)²]||Fit relative to mean baseline; unitless, ≤ 1, may be below 0", BdPurple)),

        Bds("bigdata_classification_logistic", "classification_models", "Logistic Regression produces a class probability",
            "A threshold converts the probability into a known class label.", BdLayout.Chart,
            "The word Regression is in the name, but the model performs classification.",
            Bdi("Input example", "Vibration root mean square: 8.5 millimetres per second", BdCyan),
            Bdi("Probability", "Predicted failure probability: 0.82 (unitless)", BdOrange),
            Bdi("Threshold", "0.50", BdPurple),
            Bdi("Label", "Failure", BdRed)),

        Bdt("bigdata_classification_trees", "classification_models", "Classification model trade-offs",
            "Random Forest combines tree votes; XGBoost adds boosted trees; Logistic Regression remains simpler to explain.",
            "Choose from validated performance, latency, risk, and explainability—not model popularity.",
            new[] { "Dimension", "Logistic", "Random Forest", "XGBoost" },
            Bdi("Mechanism", "Probability from a linear log-odds model||Aggregate randomized tree votes||Sequentially reduce ensemble loss", BdCyan),
            Bdi("Explainability", "Usually highest||Medium||Usually lowest of these three", BdGreen),
            Bdi("Nonlinear patterns", "Limited without engineered terms||Strong||Strong", BdOrange),
            Bdi("Tuning need", "Low-medium||Medium||Medium-high", BdPurple)),

        Bds("bigdata_classification_metrics", "classification_models", "Classification metrics: precision, recall, and F1 score",
            "Read the confusion matrix first. Precision and recall use different denominators; the F1 score balances both with a harmonic mean.", BdLayout.Matrix,
            "F1 is not accuracy: it is high only when precision and recall are both high, and it does not directly reward true negatives.",
            Bdi("True positive", "TP = 40\nFailure correctly detected", BdGreen),
            Bdi("False positive", "FP = 10\nNormal case triggers a false alert", BdOrange),
            Bdi("False negative", "FN = 40\nFailure is missed", BdRed),
            Bdi("True negative", "TN = 910\nNormal case correctly left unflagged", BdCyan)),

        Bds("bigdata_classification_imbalance", "classification_models", "Why class imbalance makes accuracy misleading",
            "If only 1 of 100 records is a failure, predicting Normal for all records is 99% accurate but detects no failures.", BdLayout.Chart,
            "Always inspect the rare-class recall and the confusion matrix when missing that class matters.",
            Bdi("99 Normal", "correct majority predictions", BdGreen),
            Bdi("1 Failure", "missed -> failure recall = 0%", BdRed)),

        Bds("bigdata_kmeans_steps", "kmeans", "K-Means repeats assignment and center update",
            "Choose the number of clusters, initialize one center per cluster, assign every point to its nearest center, move centers to the mean, and repeat.", BdLayout.Scatter,
            "The algorithm settles at a local solution, so initialization and repeated runs can matter.",
            Bdi("1  Choose", "Group count\nOne center\nper group", BdBlue),
            Bdi("2  Assign", "Send every record\nto its nearest center", BdCyan),
            Bdi("3  Update", "Move each center\nto its record mean", BdOrange),
            Bdi("4  Repeat", "Assign again\nUpdate again\nStop when stable", BdGreen)),

        Bdt("bigdata_kmeans_scaling", "kmeans", "Scale features before distance-based clustering",
            "A feature measured up to 10,000 can dominate a fraction from 0 to 1 even when both are important.",
            "Fit scaling on training data. Standardized values are unitless; the original physical measurements are not changed.",
            new[] { "Feature / meaning", "Raw physical value", "Standardized value" },
            Bdi("Motor speed", "0 to 10,000 revolutions per minute||typically about -3 to +3 standardized score (unitless)", BdRed),
            Bdi("Oil ratio", "0 to 1 fraction (unitless)||typically about -3 to +3 standardized score (unitless)", BdOrange),
            Bdi("Distance effect", "Speed differences dominate distance before scaling||features contribute on comparable numerical scales after scaling", BdGreen)),

        Bds("bigdata_kmeans_elbow", "kmeans", "Elbow method: choose a defensible number of clusters",
            "Plot within-cluster error against the number of clusters and look for sharply diminishing improvement.", BdLayout.Chart,
            "The elbow is a heuristic; domain meaning still matters.",
            Bdi("Horizontal coordinate", "Candidate number of clusters: 1 through 8", BdBlue),
            Bdi("Vertical coordinate", "Within-cluster sum of squares: total squared distance to assigned centers", BdCyan),
            Bdi("Elbow interpretation", "At 3 clusters, adding more clusters reduces error much less", BdOrange)),

        Bds("bigdata_kmeans_interpretation", "kmeans", "A discovered cluster is evidence to investigate",
            "Check records, sensors, operating context, and repeatability before naming a small unusual group as a fault.", BdLayout.Scatter,
            "Clustering reveals structure; engineering evidence determines what that structure means.",
            Bdi("Cluster A", "Normal operating region", BdGreen),
            Bdi("Cluster B", "Another common mode", BdCyan),
            Bdi("Small cluster", "High heat + vibration", BdRed)),

        Bds("bigdata_evaluation_honest", "evaluation", "Honest evaluation: develop, lock, test once, then deploy",
            "Allowed: tune repeatedly with development validation results. Forbidden: use held-out test results to tune the same pipeline.", BdLayout.Flow,
            "The allowed tuning loop stays inside development data. Freeze every choice before the held-out test; never return its results to that loop.",
            Bdi("Develop", "INPUT: 1,000 labeled rows\nDO: reserve 200; learn on 800\nOUTPUT: candidate pipeline", BdBlue),
            Bdi("Tune with validation", "TRY: candidate settings\nUSE: development validation scores\nLOOP: adjust + repeat; then freeze", BdPurple),
            Bdi("Final held-out test", "INPUT: 200 untouched rows\nDO: run the frozen pipeline once\nOUTPUT: final unbiased metrics", BdGreen),
            Bdi("Deploy + monitor", "INPUT: future records\nDO: predict; log outcome + latency\nMONITOR: drift + quality + metrics", BdOrange)),

        Bds("bigdata_evaluation_overfitting", "evaluation", "Overfitting creates a train-test gap",
            "A model can improve on training records while becoming worse on unseen records.", BdLayout.Chart,
            "Possible controls: simpler model, regularization, cross-validation, or more representative data.",
            Bdi("Train score", "0.99", BdGreen),
            Bdi("Test score", "0.70", BdRed),
            Bdi("Diagnosis", "train-test gap", BdOrange)),

        Bdt("bigdata_evaluation_metric_selection", "evaluation", "Choose evidence from the task and risk",
            "No single metric proves every model useful.",
            "A metric is meaningful only when tied to the consequence of the prediction.",
            new[] { "Task", "Useful evidence", "Risk question" },
            Bdi("Regression", "Mean absolute error / root mean squared error / coefficient of determination||How costly are numeric misses?", BdCyan),
            Bdi("Classification", "Precision / recall / F1 score / confusion matrix||Which false decision is costly?", BdOrange),
            Bdi("Clustering", "Silhouette + stability + domain review||Are groups separated and meaningful?", BdPurple)),

        Bdt("bigdata_requirements_measurable", "requirements", "A testable analytics requirement has five fields",
            "State the TARGET, INPUTS, METRIC + THRESHOLD, the DATA reserved for an independent test, and how the result is ACTED ON.",
            "Example: predict failure ≥ 24 h ahead; recall ≥ 90% and false-positive rate ≤ 5% on later untouched records; alert maintenance within 5 min.",
            new[] { "FIELD", "REQUIRED VALUE", "PASS / FAIL CHECK" },
            Bdi("1  TARGET", "Defined machine-failure event\nPredict ≥ 24 h before the event||Label spec approved\nAlert ≥ 24 h before failure", BdBlue),
            Bdi("2  INPUTS", "Sensor + maintenance fields\nAvailable at prediction time||Schema, source, units,\nand availability audit", BdBlue),
            Bdi("3  METRIC +\nTHRESHOLD", "Failure recall ≥ 90%\nFalse-positive rate ≤ 5%||Held-out matrix\nBoth thresholds pass", BdBlue),
            Bdi("4  TEST DATA", "Later records with known outcomes\nNot used to train or tune||Later than training data\nCoverage + failure count", BdBlue),
            Bdi("5  ACTED ON", "Issue a maintenance alert\nwithin 5 min of the prediction||Alert log + end-to-end\nlatency check", BdBlue)),

        Bdt("bigdata_requirements_tool_selection", "requirements", "Choose from the data characteristics and the question",
            "Identify scale, structure, relationship pattern, target type, and label availability before selecting a tool.",
            "The same system may use several tools because storage, processing, querying, and modeling are different roles.",
            new[] { "Data / question cue", "What it implies", "Suitable role or tool" },
            Bdi("50 terabytes of logs", "Distributed storage and repeated parallel transforms||Hadoop Distributed File System + Apache Spark", BdBlue),
            Bdi("Stable tables; exact joins", "Structured relational queries and rules||Relational Structured Query Language database", BdCyan),
            Bdi("Supplier → part → batch paths", "Relationships and traversal are central||Graph database", BdPurple),
            Bdi("Known continuous target", "Predict a numeric value from labeled rows||Regression", BdGreen),
            Bdi("Known category labels", "Predict a class or probability||Classification", BdRed),
            Bdi("No target labels; find groups", "Discover similar records from distance||K-Means", BdOrange)),

        Bds("bigdata_system_final_intro", "final_synthesis", "One valid batch analytics reference flow",
            "This concept synthesis checks component roles; it is not the only architecture used by every Big Data system.", BdLayout.Architecture,
            "Sources -> distributed storage -> processing -> serving database -> model -> dashboard or action.",
            Bdi("1  Data sources", "sensor: 82 degrees Celsius\nlog status: running\nimage frame: 17", BdBlue),
            Bdi("2  Distributed storage", "Hadoop Distributed File System\nBlock 17 plus replicas\npersistent storage", BdCyan),
            Bdi("3  Parallel processing", "Apache Spark parses and cleans records\noutput: one feature row", BdPurple),
            Bdi("4  Serving database", "Relational table returns an exact row\ngraph database returns a connected path", BdOrange),
            Bdi("5  Model prediction", "Machine-learning model version 7\noutput: failure probability 0.82", BdGreen),
            Bdi("6  User action", "Show evidence to the user\nissue a maintenance alert", BdRed)),
    };

    [MenuItem("Tools/Training/Create Level5 Big Data Teaching Screens")]
    public static void ExecuteBigData()
    {
        ExecuteBigDataInternal(false);
    }

    [MenuItem("Tools/Training/Rebuild Level5 Big Data Teaching Screens (Overwrite)")]
    public static void ExecuteBigDataOverwrite()
    {
        ExecuteBigDataInternal(true);
    }

    public static void ExecuteBigDataClassificationFlowOverwrite()
    {
        for (int i = 0; i < BigDataScreens.Length; i++)
        {
            if (BigDataScreens[i].stepId == "bigdata_task_classification")
            {
                CreateBigDataScreen(BigDataScreens[i], true);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                return;
            }
        }
        Debug.LogError("SetupEditableTeachingScreens: bigdata_task_classification definition was not found.");
    }

    [MenuItem("Tools/Training/Rebuild Level5 Big Data NoSQL Families Screen (Overwrite)")]
    public static void ExecuteBigDataNoSqlFamiliesOverwriteMenu()
    {
        Debug.Log(ExecuteBigDataNoSqlFamiliesOverwrite());
    }

    public static string ExecuteBigDataNoSqlFamiliesOverwrite()
    {
        EnsureFolder(Level5BigDataFolder);
        for (int i = 0; i < BigDataScreens.Length; i++)
        {
            BdScreen definition = BigDataScreens[i];
            if (definition.stepId != "bigdata_nosql_families")
            {
                continue;
            }

            EnsureFolder($"{Level5BigDataFolder}/{definition.folder}");
            CreateBigDataScreen(definition, true);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return "Rebuilt 1/1 Big Data NoSQL-families teaching screen.";
        }

        return "Big Data NoSQL-families definition was not found.";
    }

    [MenuItem("Tools/Training/Rebuild Level5 Big Data Topic 4 Graph Screens (Overwrite)")]
    public static void ExecuteBigDataGraphTopicOverwriteMenu()
    {
        Debug.Log(ExecuteBigDataGraphTopicOverwrite());
    }

    public static string ExecuteBigDataGraphTopicOverwrite()
    {
        EnsureFolder(Level5BigDataFolder);
        int rebuilt = 0;
        for (int i = 0; i < BigDataScreens.Length; i++)
        {
            BdScreen definition = BigDataScreens[i];
            if (definition.stepId != "bigdata_graph_model"
                && definition.stepId != "bigdata_graph_use_cases")
            {
                continue;
            }

            EnsureFolder($"{Level5BigDataFolder}/{definition.folder}");
            CreateBigDataScreen(definition, true);
            rebuilt++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return $"Rebuilt {rebuilt}/2 Big Data Topic 4 graph teaching screens.";
    }

    [MenuItem("Tools/Training/Rebuild Level5 Big Data Graph Model Screen (Overwrite)")]
    public static void ExecuteBigDataGraphModelOverwriteMenu()
    {
        Debug.Log(ExecuteBigDataGraphModelOverwrite());
    }

    public static string ExecuteBigDataGraphModelOverwrite()
    {
        EnsureFolder(Level5BigDataFolder);
        for (int i = 0; i < BigDataScreens.Length; i++)
        {
            BdScreen definition = BigDataScreens[i];
            if (definition.stepId != "bigdata_graph_model")
            {
                continue;
            }

            EnsureFolder($"{Level5BigDataFolder}/{definition.folder}");
            CreateBigDataScreen(definition, true);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return "Rebuilt 1/1 Big Data graph-model teaching screen.";
        }

        return "Big Data graph-model definition was not found.";
    }

    [MenuItem("Tools/Training/Rebuild Level5 Big Data Topic 5 Pipeline Screens (Overwrite)")]
    public static void ExecuteBigDataPipelineTopicOverwriteMenu()
    {
        Debug.Log(ExecuteBigDataPipelineTopicOverwrite());
    }

    public static string ExecuteBigDataPipelineTopicOverwrite()
    {
        EnsureFolder(Level5BigDataFolder);
        int rebuilt = 0;
        for (int i = 0; i < BigDataScreens.Length; i++)
        {
            BdScreen definition = BigDataScreens[i];
            if (definition.stepId != "bigdata_pipeline_quality"
                && definition.stepId != "bigdata_pipeline_modeling"
                && definition.stepId != "bigdata_pipeline_deploy_monitor")
            {
                continue;
            }

            EnsureFolder($"{Level5BigDataFolder}/{definition.folder}");
            CreateBigDataScreen(definition, true);
            rebuilt++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return $"Rebuilt {rebuilt}/3 Big Data Topic 5 pipeline teaching screens.";
    }

    [MenuItem("Tools/Training/Rebuild Level5 Big Data Measurable Requirement Screen (Overwrite)")]
    public static void ExecuteBigDataRequirementsMeasurableOverwriteMenu()
    {
        Debug.Log(ExecuteBigDataRequirementsMeasurableOverwrite());
    }

    public static string ExecuteBigDataRequirementsMeasurableOverwrite()
    {
        EnsureFolder(Level5BigDataFolder);
        for (int i = 0; i < BigDataScreens.Length; i++)
        {
            BdScreen definition = BigDataScreens[i];
            if (definition.stepId != "bigdata_requirements_measurable")
            {
                continue;
            }

            EnsureFolder($"{Level5BigDataFolder}/{definition.folder}");
            CreateBigDataScreen(definition, true);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return "Rebuilt 1/1 Big Data measurable-requirement teaching screen.";
        }

        return "Big Data measurable-requirement definition was not found.";
    }

    public static string ExecuteBigDataRangeOverwrite(int startIndex, int count)
    {
        EnsureFolder(Level5BigDataFolder);
        ConfigureBigDataConceptImages();
        int start = Mathf.Clamp(startIndex, 0, BigDataScreens.Length);
        int end = Mathf.Clamp(start + Mathf.Max(0, count), start, BigDataScreens.Length);
        for (int i = start; i < end; i++)
        {
            CreateBigDataScreen(BigDataScreens[i], true);
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return $"Rebuilt Big Data prefabs {start + 1}-{end} of {BigDataScreens.Length}.";
    }

    public static void ExecuteBigDataConceptExplanationOverwrite()
    {
        EnsureFolder(Level5BigDataFolder);
        ConfigureBigDataConceptImages();
        for (int i = 0; i < BigDataScreens.Length; i++)
        {
            BdScreen definition = BigDataScreens[i];
            if (IsBdConceptImageStep(definition.stepId) || IsBdEditableConceptStep(definition.stepId))
            {
                CreateBigDataScreen(definition, true);
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    public static void ExecuteBigDataExpandedExplanationOverwrite()
    {
        string[] stepIds =
        {
            "bigdata_mapreduce_flow",
            "bigdata_pipeline_modeling",
            "bigdata_regression_forest",
            "bigdata_kmeans_steps",
            "bigdata_evaluation_honest",
        };
        for (int i = 0; i < BigDataScreens.Length; i++)
        {
            for (int j = 0; j < stepIds.Length; j++)
            {
                if (BigDataScreens[i].stepId == stepIds[j])
                {
                    CreateBigDataScreen(BigDataScreens[i], true);
                    break;
                }
            }
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static bool IsBdConceptImageStep(string stepId)
    {
        for (int i = 0; i < BigDataConceptImageStepIds.Length; i++)
        {
            if (string.Equals(BigDataConceptImageStepIds[i], stepId, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    private static bool IsBdEditableConceptStep(string stepId)
    {
        for (int i = 0; i < BigDataEditableConceptStepIds.Length; i++)
        {
            if (string.Equals(BigDataEditableConceptStepIds[i], stepId, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    [MenuItem("Tools/Training/Validate Level5 Big Data Teaching Screens")]
    public static void ValidateBigDataTeachingScreensMenu()
    {
        Debug.Log(ValidateBigDataTeachingScreens());
    }

    public static bool TryGetBigDataTeachingScreenPrefabFolder(string stepId, out string folder)
    {
        for (int i = 0; i < BigDataScreens.Length; i++)
        {
            if (string.Equals(BigDataScreens[i].stepId, stepId, StringComparison.Ordinal))
            {
                folder = Level5BigDataFolder + "/" + BigDataScreens[i].folder;
                return true;
            }
        }

        folder = null;
        return false;
    }

    public static string ValidateBigDataTeachingScreens()
    {
        List<string> issues = new List<string>();
        if (BigDataScreens.Length != ExpectedBigDataScreenCount)
        {
            issues.Add($"definition count {BigDataScreens.Length} != {ExpectedBigDataScreenCount}");
        }

        HashSet<string> stepIds = new HashSet<string>(StringComparer.Ordinal);
        HashSet<string> dialogueLineIds = new HashSet<string>(StringComparer.Ordinal);
        int dialogueLineCount = 0;
        int playerLineCount = 0;
        int valid = 0;
        for (int i = 0; i < BigDataScreens.Length; i++)
        {
            BdScreen definition = BigDataScreens[i];
            if (!stepIds.Add(definition.stepId))
            {
                issues.Add("duplicate stepId " + definition.stepId);
            }

            string path = GetBigDataPrefabPath(definition);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                issues.Add("missing prefab " + path);
                continue;
            }

            ValidateBigDataDialogueHighlights(
                definition,
                prefab,
                issues,
                dialogueLineIds,
                ref dialogueLineCount,
                ref playerLineCount);

            TeachingFullScreenPage page = prefab.GetComponent<TeachingFullScreenPage>();
            if (page == null || page.stepId != definition.stepId)
            {
                issues.Add(definition.stepId + ": TeachingFullScreenPage stepId mismatch");
                continue;
            }

            TMP_Text[] texts = prefab.GetComponentsInChildren<TMP_Text>(true);
            int minimumTextCount = IsBdConceptImageStep(definition.stepId) ? 3 : 4;
            if (texts.Length < minimumTextCount)
            {
                issues.Add(definition.stepId + ": too few editable text elements");
                continue;
            }

            bool hasUndersizedText = false;
            for (int textIndex = 0; textIndex < texts.Length; textIndex++)
            {
                if (texts[textIndex].fontSizeMin + 0.01f < BigDataMinimumFontSize)
                {
                    hasUndersizedText = true;
                    break;
                }
            }
            if (hasUndersizedText)
            {
                issues.Add(definition.stepId + $": contains text below {BigDataMinimumFontSize:0} pt minimum");
                continue;
            }

            TeachingArrowHeadGraphic[] arrowHeads = prefab.GetComponentsInChildren<TeachingArrowHeadGraphic>(true);
            bool hasOversizedArrow = false;
            for (int arrowIndex = 0; arrowIndex < arrowHeads.Length; arrowIndex++)
            {
                RectTransform rect = arrowHeads[arrowIndex].rectTransform;
                Vector2 anchorSpan = rect.anchorMax - rect.anchorMin;
                if (anchorSpan.x > 0.032f || anchorSpan.y > 0.07f)
                {
                    hasOversizedArrow = true;
                    break;
                }
            }
            if (hasOversizedArrow)
            {
                issues.Add(definition.stepId + ": contains an oversized native arrowhead");
                continue;
            }

            valid++;
        }

        if (dialogueLineCount != ExpectedBigDataDialogueLineCount)
        {
            issues.Add($"screen-context dialogue line count {dialogueLineCount} != {ExpectedBigDataDialogueLineCount}");
        }
        if (playerLineCount != ExpectedBigDataPlayerLineCount)
        {
            issues.Add($"screen-context player line count {playerLineCount} != {ExpectedBigDataPlayerLineCount}");
        }

        if (issues.Count == 0)
        {
            return $"Level5 Big Data teaching screens: {valid}/{ExpectedBigDataScreenCount} prefabs valid.";
        }

        StringBuilder builder = new StringBuilder();
        builder.AppendLine($"Level5 Big Data teaching screens: {issues.Count} issue(s)");
        for (int i = 0; i < issues.Count; i++)
        {
            builder.AppendLine("- " + issues[i]);
        }
        return builder.ToString();
    }

    private static void ExecuteBigDataInternal(bool overwrite)
    {
        EnsureFolder(Level5BigDataFolder);
        ConfigureBigDataConceptImages();
        ConfigureBigDataAnalyticsTaskVisuals();
        for (int i = 0; i < BigDataScreens.Length; i++)
        {
            CreateBigDataScreen(BigDataScreens[i], overwrite);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"SetupEditableTeachingScreens: processed {BigDataScreens.Length} Level5 Big Data teaching screens.");
        Debug.Log(ValidateBigDataTeachingScreens());
    }

    private static string GetBigDataPrefabPath(BdScreen definition)
    {
        return $"{Level5BigDataFolder}/{definition.folder}/{definition.stepId}.prefab";
    }

    private static void ConfigureBigDataConceptImages()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        for (int i = 0; i < BigDataConceptImageStepIds.Length; i++)
        {
            ConfigureBigDataVisual(BigDataConceptImageStepIds[i]);
        }
    }

    private static void ConfigureBigDataVisual(string assetName)
    {
        string assetPath = $"{Level5BigDataVisualFolder}/{assetName}.png";
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning("SetupEditableTeachingScreens: missing Big Data visual " + assetPath);
            return;
        }

        bool changed = importer.textureType != TextureImporterType.Sprite ||
                       importer.spriteImportMode != SpriteImportMode.Single ||
                       importer.mipmapEnabled || importer.wrapMode != TextureWrapMode.Clamp;
        if (!changed)
        {
            return;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.SaveAndReimport();
    }

    private static void CreateBigDataScreen(BdScreen definition, bool overwrite)
    {
        string path = GetBigDataPrefabPath(definition);
        if (!overwrite && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            Debug.Log($"SetupEditableTeachingScreens: {path} exists; keeping user-editable prefab.");
            return;
        }

        GameObject root = CreatePageRoot(definition.stepId);
        CreatePanel(root.transform, "Background", Vector2.zero, Vector2.one, new Color(0.025f, 0.035f, 0.052f, 1f));
        CreatePanel(root.transform, "HeaderGlow", new Vector2(0f, 0.84f), new Vector2(1f, 1f), new Color(0.03f, 0.16f, 0.22f, 0.55f));

        TMP_Text title = CreateText(root.transform, "Title", definition.title, new Vector2(0.04f, 0.935f), new Vector2(0.96f, 0.995f), 40, TextAlignmentOptions.Left);
        title.fontSizeMin = 28f;
        title.fontStyle = FontStyles.Bold;
        title.color = Color.white;

        TMP_Text subtitle = CreateText(root.transform, "Subtitle", definition.subtitle, new Vector2(0.04f, 0.845f), new Vector2(0.96f, 0.93f), 30, TextAlignmentOptions.Left);
        subtitle.fontSizeMin = 23f;
        subtitle.color = new Color(0.78f, 0.90f, 0.98f, 1f);

        RectTransform content = CreatePanel(root.transform, "SemanticDiagram", new Vector2(0.035f, 0.105f), new Vector2(0.965f, 0.835f), new Color(0.035f, 0.050f, 0.074f, 0.98f));
        BuildBigDataLayout(content, definition);

        TMP_Text footer = CreateText(root.transform, "Footer", definition.footer, new Vector2(0.045f, 0.005f), new Vector2(0.955f, 0.095f), 30, TextAlignmentOptions.Center);
        footer.fontSizeMin = 22f;
        footer.color = new Color(0.65f, 0.87f, 0.96f, 1f);

        EnforceBigDataMinimumTypography(root);
        SavePrefab(root, path);
    }

    private static void EnforceBigDataMinimumTypography(GameObject root)
    {
        TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            TMP_Text text = texts[i];
            float targetSize = Mathf.Max(BigDataMinimumFontSize, text.fontSize, text.fontSizeMax);
            text.enableAutoSizing = true;
            text.fontSize = targetSize;
            text.fontSizeMin = BigDataMinimumFontSize;
            text.fontSizeMax = targetSize;
        }
    }

    private static void BuildBigDataLayout(RectTransform content, BdScreen definition)
    {
        if (TryBuildBdAnalyticsTaskLayout(content, definition))
        {
            return;
        }

        if (definition.stepId == "bigdata_nosql_families")
        {
            BuildBdNoSqlFamilies(content, definition);
            return;
        }

        if (TryBuildBdConceptImage(content, definition))
        {
            return;
        }

        switch (definition.layout)
        {
            case BdLayout.Flow:
            case BdLayout.Architecture:
                BuildBdFlow(content, definition);
                break;
            case BdLayout.Comparison:
                BuildBdComparison(content, definition);
                break;
            case BdLayout.Network:
                BuildBdNetwork(content, definition);
                break;
            case BdLayout.DataTable:
                BuildBdDataTable(content, definition);
                break;
            case BdLayout.Scatter:
                BuildBdScatter(content, definition);
                break;
            case BdLayout.Chart:
                BuildBdChart(content, definition);
                break;
            case BdLayout.Matrix:
                BuildBdMatrix(content, definition);
                break;
            case BdLayout.TreeEnsemble:
                BuildBdTreeEnsemble(content, definition);
                break;
            case BdLayout.Requirement:
                BuildBdRequirement(content, definition);
                break;
            default:
                BuildBdCards(content, definition);
                break;
        }
    }

    private static bool TryBuildBdConceptImage(RectTransform content, BdScreen definition)
    {
        bool usesConceptImage = false;
        for (int i = 0; i < BigDataConceptImageStepIds.Length; i++)
        {
            if (string.Equals(BigDataConceptImageStepIds[i], definition.stepId, StringComparison.Ordinal))
            {
                usesConceptImage = true;
                break;
            }
        }

        if (!usesConceptImage)
        {
            return false;
        }

        string resourcePath = $"Training/TeachingScreens/level5/bigdata/visuals/{definition.stepId}";
        Sprite sprite = Resources.Load<Sprite>(resourcePath);
        if (sprite == null)
        {
            Debug.LogWarning("SetupEditableTeachingScreens: concept image could not be loaded at Resources/" + resourcePath);
            return false;
        }

        if (definition.stepId == "bigdata_regression_metrics")
        {
            RectTransform formulaPanel = CreateImagePanel(content, "RegressionFormulaImage", resourcePath,
                new Vector2(0.045f, 0.20f), new Vector2(0.955f, 0.985f));
            formulaPanel.GetComponent<Image>().color = new Color(0.02f, 0.035f, 0.07f, 1f);
            TMP_Text formulaCaption = CreateText(content, "FormulaMeaning",
                "Mean absolute error: average absolute miss.\nRoot mean squared error: larger misses receive more weight.\nCoefficient of determination: performance relative to the mean baseline.",
                new Vector2(0.025f, 0.01f), new Vector2(0.975f, 0.19f), 30, TextAlignmentOptions.Center);
            formulaCaption.fontSizeMin = 30f;
            formulaCaption.fontStyle = FontStyles.Bold;
            formulaCaption.color = new Color(0.70f, 0.90f, 0.98f, 1f);
            return true;
        }

        RectTransform imagePanel = CreateImagePanel(content, "TeachingInfographic", resourcePath,
            new Vector2(0.01f, 0.01f), new Vector2(0.99f, 0.99f));
        imagePanel.GetComponent<Image>().color = new Color(0.02f, 0.035f, 0.07f, 1f);

        return true;
    }

    private static void BuildBdConceptLegend(RectTransform content, BdScreen definition, Vector2 min, Vector2 max)
    {
        RectTransform legend = CreatePanel(content, "NumberedExplanation", min, max, BdPanel);
        TMP_Text heading = CreateText(legend, "Heading", "WHAT EACH NUMBER MEANS",
            new Vector2(0.04f, 0.92f), new Vector2(0.96f, 0.985f), 18, TextAlignmentOptions.Center);
        heading.fontSizeMin = 14f;
        heading.fontStyle = FontStyles.Bold;
        heading.color = new Color(0.65f, 0.87f, 0.96f, 1f);

        int count = definition.items == null ? 0 : definition.items.Length;
        const float gap = 0.012f;
        float available = 0.90f - gap * (count + 1);
        float rowHeight = available / Mathf.Max(1, count);
        int titleSize = count >= 6 ? 16 : 18;
        int detailSize = count >= 5 ? 13 : 15;
        for (int i = 0; i < count; i++)
        {
            float top = 0.90f - gap - i * (rowHeight + gap);
            float bottom = top - rowHeight;
            Color rowColor = i % 2 == 0 ? new Color(0.075f, 0.105f, 0.14f, 0.94f) : new Color(0.055f, 0.080f, 0.11f, 0.94f);
            RectTransform row = CreatePanel(legend, "Explanation_" + i, new Vector2(0.025f, bottom), new Vector2(0.975f, top), rowColor);
            CreatePanel(row, "Accent", new Vector2(0f, 0f), new Vector2(0.018f, 1f), definition.items[i].accent);
            CreateBdNumberBadge(row, "Number", i + 1, new Vector2(0.09f, 0.50f), definition.items[i].accent, 0.055f, 0.20f, 22);

            TMP_Text title = CreateText(row, "Title", definition.items[i].title,
                new Vector2(0.17f, 0.68f), new Vector2(0.97f, 0.96f), titleSize, TextAlignmentOptions.Left);
            title.fontSizeMin = Mathf.Max(13f, titleSize - 4f);
            title.fontStyle = FontStyles.Bold;
            title.color = Color.white;
            TMP_Text detail = CreateText(row, "Detail", definition.items[i].detail.Replace("||", "; "),
                new Vector2(0.17f, 0.04f), new Vector2(0.97f, 0.70f), detailSize, TextAlignmentOptions.Left);
            detail.fontSizeMin = Mathf.Max(11f, detailSize - 4f);
            detail.color = new Color(0.79f, 0.90f, 0.96f, 1f);
        }
    }

    private static void CreateBdNumberBadge(Transform parent, string name, int number, Vector2 center, Color accent, float halfWidth = 0.025f, float halfHeight = 0.034f, int fontSize = 18)
    {
        RectTransform shadow = CreatePanel(parent, name + "Shadow",
            center - new Vector2(halfWidth + 0.006f, halfHeight + 0.006f),
            center + new Vector2(halfWidth + 0.006f, halfHeight + 0.006f), new Color(0.01f, 0.02f, 0.03f, 0.96f));
        RectTransform badge = CreatePanel(parent, name,
            center - new Vector2(halfWidth, halfHeight), center + new Vector2(halfWidth, halfHeight), accent);
        TMP_Text text = CreateText(badge, "Text", number.ToString(), Vector2.zero, Vector2.one, fontSize, TextAlignmentOptions.Center);
        text.fontSizeMin = Mathf.Max(13f, fontSize - 5f);
        text.fontStyle = FontStyles.Bold;
        text.color = Color.white;
        shadow.SetAsLastSibling();
        badge.SetAsLastSibling();
    }

    private static Vector2[] GetBdConceptMarkerPositions(string stepId)
    {
        switch (stepId)
        {
            case "bigdata_mapreduce_flow":
                return new[] { new Vector2(0.14f, 0.53f), new Vector2(0.33f, 0.53f), new Vector2(0.53f, 0.53f), new Vector2(0.73f, 0.53f), new Vector2(0.91f, 0.53f) };
            case "bigdata_spark_iteration":
                return new[] { new Vector2(0.16f, 0.52f), new Vector2(0.32f, 0.52f), new Vector2(0.49f, 0.52f), new Vector2(0.70f, 0.40f), new Vector2(0.90f, 0.52f) };
            case "bigdata_pipeline_quality":
                return new[] { new Vector2(0.18f, 0.53f), new Vector2(0.42f, 0.53f), new Vector2(0.67f, 0.53f), new Vector2(0.89f, 0.53f) };
            case "bigdata_pipeline_modeling":
                return new[] { new Vector2(0.15f, 0.53f), new Vector2(0.28f, 0.53f), new Vector2(0.49f, 0.70f), new Vector2(0.68f, 0.70f), new Vector2(0.88f, 0.53f) };
            case "bigdata_pipeline_deploy_monitor":
                return new[] { new Vector2(0.24f, 0.72f), new Vector2(0.51f, 0.72f), new Vector2(0.64f, 0.33f), new Vector2(0.30f, 0.32f) };
            case "bigdata_task_classification":
                return new[] { new Vector2(0.18f, 0.72f), new Vector2(0.18f, 0.55f), new Vector2(0.51f, 0.70f), new Vector2(0.82f, 0.30f) };
            case "bigdata_regression_forest":
                return new[] { new Vector2(0.53f, 0.74f), new Vector2(0.53f, 0.51f), new Vector2(0.53f, 0.27f), new Vector2(0.82f, 0.51f) };
            case "bigdata_regression_xgboost":
                return new[] { new Vector2(0.13f, 0.52f), new Vector2(0.35f, 0.52f), new Vector2(0.60f, 0.42f), new Vector2(0.86f, 0.52f) };
            case "bigdata_kmeans_steps":
                return new[] { new Vector2(0.28f, 0.72f), new Vector2(0.72f, 0.72f), new Vector2(0.72f, 0.29f), new Vector2(0.28f, 0.29f) };
            case "bigdata_evaluation_honest":
                return new[] { new Vector2(0.34f, 0.61f), new Vector2(0.55f, 0.65f), new Vector2(0.60f, 0.31f), new Vector2(0.86f, 0.51f) };
            case "bigdata_system_final_intro":
                return new[] { new Vector2(0.10f, 0.52f), new Vector2(0.29f, 0.52f), new Vector2(0.47f, 0.52f), new Vector2(0.62f, 0.52f), new Vector2(0.77f, 0.52f), new Vector2(0.91f, 0.52f) };
            default:
                return Array.Empty<Vector2>();
        }
    }

    private static void BuildBdNoSqlFamilies(RectTransform content, BdScreen definition)
    {
        if (definition.items == null || definition.items.Length < 4)
        {
            BuildBdCards(content, definition);
            return;
        }

        RectTransform header = CreatePanel(
            content,
            "ComparisonHeader",
            new Vector2(0.015f, 0.89f),
            new Vector2(0.985f, 0.985f),
            new Color(0.055f, 0.16f, 0.21f, 0.98f));
        CreateBdNoSqlHeaderText(header, "ModelHeader", "MODEL", new Vector2(0.025f, 0.08f), new Vector2(0.185f, 0.92f));
        CreateBdNoSqlHeaderText(header, "ShapeHeader", "STORED SHAPE", new Vector2(0.205f, 0.08f), new Vector2(0.62f, 0.92f));
        CreateBdNoSqlHeaderText(header, "QuestionHeader", "BEST QUESTION", new Vector2(0.64f, 0.08f), new Vector2(0.98f, 0.92f));

        string[] technologies = { "Redis", "MongoDB", "Cassandra", "Neo4j" };
        string[] questions =
        {
            "Known exact key:\nWhat is M17's complete current status?",
            "Query nested fields:\nWhich machines have sensors.temp above 80?",
            "Known machine + day:\nRead temp and vibration from 10:00 to 11:00.",
            "Multi-hop path:\nWhich machines depend on supplier S1?",
        };

        const float gap = 0.012f;
        const float rowTopStart = 0.875f;
        const float rowHeight = 0.204f;
        for (int i = 0; i < 4; i++)
        {
            float top = rowTopStart - i * (rowHeight + gap);
            float bottom = top - rowHeight;
            RectTransform row = CreatePanel(
                content,
                "NoSqlFamily_" + i,
                new Vector2(0.015f, bottom),
                new Vector2(0.985f, top),
                i % 2 == 0 ? BdPanelLight : new Color(0.045f, 0.065f, 0.09f, 0.98f));
            CreatePanel(row, "Accent", Vector2.zero, new Vector2(0.014f, 1f), definition.items[i].accent);
            CreatePanel(row, "ModelShapeDivider", new Vector2(0.19f, 0.08f), new Vector2(0.193f, 0.92f), new Color(0.20f, 0.34f, 0.42f, 0.72f));
            CreatePanel(row, "ShapeQuestionDivider", new Vector2(0.625f, 0.08f), new Vector2(0.628f, 0.92f), new Color(0.20f, 0.34f, 0.42f, 0.72f));

            TMP_Text family = CreateText(
                row,
                "Family",
                definition.items[i].title,
                new Vector2(0.035f, 0.36f),
                new Vector2(0.18f, 0.90f),
                32,
                TextAlignmentOptions.Left);
            family.fontSizeMin = 30f;
            family.fontStyle = FontStyles.Bold;
            family.color = definition.items[i].accent;

            TMP_Text technology = CreateText(
                row,
                "ExampleTechnology",
                technologies[i],
                new Vector2(0.035f, 0.06f),
                new Vector2(0.18f, 0.34f),
                30,
                TextAlignmentOptions.Left);
            technology.fontSizeMin = 30f;
            technology.color = new Color(0.76f, 0.87f, 0.93f, 1f);

            RectTransform storedShape = CreatePanel(
                row,
                "StoredShape",
                new Vector2(0.205f, 0.08f),
                new Vector2(0.615f, 0.92f),
                new Color(0.025f, 0.08f, 0.11f, 0.96f));
            CreateBdNoSqlStoredShape(storedShape, i, definition.items[i].accent);

            TMP_Text question = CreateText(
                row,
                "BestQuestion",
                questions[i],
                new Vector2(0.65f, 0.08f),
                new Vector2(0.975f, 0.92f),
                30,
                TextAlignmentOptions.Left);
            question.fontSizeMin = 30f;
            question.fontStyle = FontStyles.Bold;
            question.color = new Color(0.86f, 0.94f, 0.98f, 1f);
        }
    }

    private static void CreateBdNoSqlHeaderText(Transform parent, string name, string value, Vector2 min, Vector2 max)
    {
        TMP_Text text = CreateText(parent, name, value, min, max, 30, TextAlignmentOptions.Left);
        text.fontSizeMin = 30f;
        text.fontStyle = FontStyles.Bold;
        text.color = new Color(0.70f, 0.91f, 0.98f, 1f);
    }

    private static void CreateBdNoSqlStoredShape(RectTransform parent, int modelIndex, Color accent)
    {
        if (modelIndex == 0)
        {
            RectTransform key = CreatePanel(parent, "KnownKey", new Vector2(0.035f, 0.05f), new Vector2(0.43f, 0.95f), new Color(0.035f, 0.13f, 0.17f, 0.98f));
            TMP_Text keyText = CreateText(key, "Text", "KEY\nM17:status", new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), 30, TextAlignmentOptions.Center);
            keyText.fontSizeMin = 30f;
            keyText.fontStyle = FontStyles.Bold;
            keyText.color = accent;

            RectTransform valuePanel = CreatePanel(parent, "WholeValue", new Vector2(0.57f, 0.05f), new Vector2(0.965f, 0.95f), new Color(0.035f, 0.13f, 0.17f, 0.98f));
            TMP_Text valueText = CreateText(valuePanel, "Text", "VALUE\nRUNNING", new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), 30, TextAlignmentOptions.Center);
            valueText.fontSizeMin = 30f;
            valueText.fontStyle = FontStyles.Bold;
            valueText.color = Color.white;

            Vector2 arrowStart = new Vector2(0.44f, 0.50f);
            Vector2 arrowEnd = new Vector2(0.56f, 0.50f);
            CreateLine(parent, "KeyToValue", arrowStart, arrowEnd, accent, 6f);
            CreateBdArrowHead(parent, "KeyToValueArrow", arrowStart, arrowEnd, accent, 22f);
            return;
        }

        string value;
        if (modelIndex == 1)
        {
            value = "M17 {sensor:{temp:82}}\nmaintenance:[vendor,date]";
        }
        else if (modelIndex == 2)
        {
            value = "PARTITION: M17|08-01\n10:00-11:00 -> temp,vib";
        }
        else
        {
            value = "Supplier -> Part -> Batch -> Machine";
        }

        TMP_Text shapeText = CreateText(
            parent,
            modelIndex == 1 ? "NestedDocument" : modelIndex == 2 ? "PartitionedWideRow" : "ConnectedPath",
            value,
            new Vector2(0.035f, 0.05f),
            new Vector2(0.965f, 0.95f),
            30,
            TextAlignmentOptions.Center);
        shapeText.fontSizeMin = 30f;
        shapeText.fontStyle = FontStyles.Bold;
        shapeText.color = modelIndex == 1 ? new Color(0.64f, 0.95f, 0.78f, 1f) : modelIndex == 2 ? new Color(0.98f, 0.82f, 0.58f, 1f) : new Color(0.80f, 0.74f, 1f, 1f);
    }

    private static void CreateBdCompactTable(Transform parent, string name, string[] headers, string[][] rows, Vector2 min, Vector2 max, int fontSize)
    {
        RectTransform table = CreatePanel(parent, name, min, max, new Color(0.035f, 0.075f, 0.11f, 0.98f));
        int columns = headers.Length;
        int rowCount = rows.Length + 1;
        float columnWidth = 1f / Mathf.Max(1, columns);
        float rowHeight = 1f / Mathf.Max(1, rowCount);
        for (int column = 0; column < columns; column++)
        {
            RectTransform header = CreatePanel(table, "Header_" + column,
                new Vector2(column * columnWidth, 1f - rowHeight), new Vector2((column + 1) * columnWidth - 0.004f, 1f),
                new Color(0.08f, 0.24f, 0.31f, 0.98f));
            TMP_Text headerText = CreateText(header, "Text", headers[column], new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f), fontSize, TextAlignmentOptions.Center);
            headerText.fontSizeMin = Mathf.Max(9f, fontSize - 5f);
            headerText.fontStyle = FontStyles.Bold;
        }
        for (int row = 0; row < rows.Length; row++)
        {
            float top = 1f - (row + 1) * rowHeight;
            float bottom = top - rowHeight;
            for (int column = 0; column < columns; column++)
            {
                RectTransform cell = CreatePanel(table, $"Row_{row}_Cell_{column}",
                    new Vector2(column * columnWidth, bottom), new Vector2((column + 1) * columnWidth - 0.004f, top - 0.004f),
                    new Color(0.06f, 0.11f, 0.15f, 0.98f));
                string value = column < rows[row].Length ? rows[row][column] : string.Empty;
                TMP_Text cellText = CreateText(cell, "Text", value, new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f), fontSize, TextAlignmentOptions.Center);
                cellText.fontSizeMin = Mathf.Max(9f, fontSize - 5f);
            }
        }
    }

    private static void BuildBdCards(RectTransform content, BdScreen definition)
    {
        if (definition.stepId == "bigdata_overview_5vs")
        {
            BuildBdFiveVsCards(content, definition);
            return;
        }

        int count = definition.items == null ? 0 : definition.items.Length;
        int columns = count <= 4 ? 2 : 3;
        int rows = Mathf.CeilToInt(count / (float)columns);
        float gap = 0.025f;
        float width = (1f - gap * (columns + 1)) / columns;
        float height = (1f - gap * (rows + 1)) / rows;
        for (int i = 0; i < count; i++)
        {
            int row = i / columns;
            int column = i % columns;
            float left = gap + column * (width + gap);
            float top = 1f - gap - row * (height + gap);
            if (definition.stepId == "bigdata_overview_definition")
            {
                CreateBdCard(content, "Card_" + i, definition.items[i], new Vector2(left, top - height), new Vector2(left + width, top),
                    32, 30, 30f, 30f, 0.72f, 0.68f);
            }
            else
            {
                CreateBdCard(content, "Card_" + i, definition.items[i], new Vector2(left, top - height), new Vector2(left + width, top));
            }
        }
    }

    private static void BuildBdFiveVsCards(RectTransform content, BdScreen definition)
    {
        int count = definition.items == null ? 0 : definition.items.Length;
        string[] headers = { "FIVE V", "DEFINITION", "FACTORY EXAMPLE", "WHY IT MATTERS" };
        float[] weights = { 0.17f, 0.25f, 0.29f, 0.29f };
        const float gap = 0.006f;
        const float headerBottom = 0.84f;
        float availableWidth = 1f - gap * (headers.Length + 1);
        float x = gap;
        for (int column = 0; column < headers.Length; column++)
        {
            float width = availableWidth * weights[column];
            RectTransform header = CreatePanel(content, "Header_" + column,
                new Vector2(x, headerBottom), new Vector2(x + width, 0.99f),
                new Color(0.07f, 0.22f, 0.30f, 0.98f));
            TMP_Text headerText = CreateText(header, "Text", headers[column],
                new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.94f), 30, TextAlignmentOptions.Center);
            headerText.fontSizeMin = 30f;
            headerText.fontStyle = FontStyles.Bold;
            x += width + gap;
        }

        float rowHeight = (headerBottom - gap * (count + 1)) / Mathf.Max(1, count);
        for (int row = 0; row < count; row++)
        {
            float top = headerBottom - gap - row * (rowHeight + gap);
            float bottom = top - rowHeight;
            string[] fields = definition.items[row].detail.Split(new[] { "||" }, StringSplitOptions.None);
            string[] values =
            {
                definition.items[row].title,
                fields.Length > 0 ? fields[0] : string.Empty,
                fields.Length > 1 ? fields[1] : string.Empty,
                fields.Length > 2 ? fields[2] : string.Empty,
            };
            x = gap;
            for (int column = 0; column < values.Length; column++)
            {
                float width = availableWidth * weights[column];
                Color baseColor = definition.items[row].accent;
                Color background = column == 0
                    ? new Color(baseColor.r, baseColor.g, baseColor.b, 0.82f)
                    : BdPanelLight;
                RectTransform cell = CreatePanel(content, $"Row_{row}_Cell_{column}",
                    new Vector2(x, bottom), new Vector2(x + width, top), background);
                TMP_Text cellText = CreateText(cell, "Text", values[column],
                    new Vector2(0.035f, 0.06f), new Vector2(0.965f, 0.94f), 30,
                    column == 0 ? TextAlignmentOptions.Center : TextAlignmentOptions.Left);
                cellText.fontSizeMin = 30f;
                if (column == 0) cellText.fontStyle = FontStyles.Bold;
                x += width + gap;
            }
        }
    }

    private static RectTransform CreateBdCard(Transform parent, string name, BdItem item, Vector2 min, Vector2 max,
        int titleSize = 32, int detailSize = 26, float titleMin = 24f, float detailMin = 20f,
        float titleBottom = 0.58f, float detailTop = 0.57f)
    {
        RectTransform card = CreatePanel(parent, name, min, max, BdPanelLight);
        CreatePanel(card, "Accent", new Vector2(0f, 0f), new Vector2(0.025f, 1f), item.accent);
        TMP_Text title = CreateText(card, "Title", item.title, new Vector2(0.07f, titleBottom), new Vector2(0.95f, 0.93f), titleSize, TextAlignmentOptions.Left);
        title.fontSizeMin = titleMin;
        title.fontStyle = FontStyles.Bold;
        title.color = Color.white;
        TMP_Text detail = CreateText(card, "Detail", item.detail, new Vector2(0.07f, 0.09f), new Vector2(0.95f, detailTop), detailSize, TextAlignmentOptions.Left);
        detail.fontSizeMin = detailMin;
        detail.color = new Color(0.80f, 0.90f, 0.96f, 1f);
        return card;
    }

    private static void CreateBdArrowHead(Transform parent, string name, Vector2 from, Vector2 to, Color color, float fontSize = 28f)
    {
        float sizeScale = Mathf.Clamp(fontSize / 28f, 0.55f, 1.25f);
        float halfWidth = 0.012f * sizeScale;
        float halfHeight = 0.027f * sizeScale;
        Vector2 direction = (to - from).normalized;
        Vector2 center = to - direction * 0.012f;

        GameObject arrowObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TeachingArrowHeadGraphic));
        arrowObject.transform.SetParent(parent, false);
        RectTransform rect = arrowObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(center.x - halfWidth, center.y - halfHeight);
        rect.anchorMax = new Vector2(center.x + halfWidth, center.y + halfHeight);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);

        TeachingArrowHeadGraphic arrow = arrowObject.GetComponent<TeachingArrowHeadGraphic>();
        arrow.color = color;
        arrow.raycastTarget = false;
        float angle = Mathf.Atan2(to.y - from.y, to.x - from.x) * Mathf.Rad2Deg;
        rect.localEulerAngles = new Vector3(0f, 0f, angle);
    }

    private static void BuildBdFlow(RectTransform content, BdScreen definition)
    {
        if (definition.stepId == "bigdata_spark_iteration")
        {
            BuildBdSparkIterationFlow(content, definition);
            return;
        }

        if (definition.stepId == "bigdata_pipeline_modeling")
        {
            BuildBdSafeSplitFlow(content, definition);
            return;
        }

        if (definition.stepId == "bigdata_evaluation_honest")
        {
            BuildBdHonestEvaluationFlow(content, definition);
            return;
        }

        if (definition.stepId == "bigdata_pipeline_deploy_monitor")
        {
            BuildBdDeployMonitorFlow(content, definition);
            return;
        }

        if (definition.stepId == "bigdata_regression_xgboost")
        {
            BuildBdBoostingFlow(content, definition);
            return;
        }

        if (definition.stepId == "bigdata_system_final_intro")
        {
            BuildBdArchitectureGrid(content, definition);
            return;
        }

        if (definition.stepId == "bigdata_mapreduce_flow")
        {
            TMP_Text example = CreateText(content, "ExampleContext",
                "WORD-COUNT EXAMPLE: Partitions 1, 2, and 3 contain separate input records. Each Map task emits (word, 1).",
                new Vector2(0.05f, 0.82f), new Vector2(0.95f, 0.97f), 30, TextAlignmentOptions.Center);
            example.fontSizeMin = 30f;
            example.fontStyle = FontStyles.Bold;
            example.color = new Color(0.64f, 0.90f, 0.98f, 1f);
        }

        int count = definition.items == null ? 0 : definition.items.Length;
        float gap = 0.025f;
        float width = (1f - gap * (count + 1)) / Mathf.Max(1, count);
        float yMin = definition.layout == BdLayout.Architecture ? 0.24f : 0.27f;
        float yMax = definition.layout == BdLayout.Architecture ? 0.80f : 0.77f;
        if (definition.stepId == "bigdata_mapreduce_flow")
        {
            yMin = 0.20f;
            yMax = 0.77f;
        }
        int titleSize = count >= 6 ? 23 : count == 5 ? 26 : 30;
        int detailSize = count >= 6 ? 18 : count == 5 ? 20 : 23;
        float titleMin = count >= 6 ? 16f : count == 5 ? 18f : 21f;
        float detailMin = count >= 6 ? 13f : count == 5 ? 15f : 17f;
        for (int i = 0; i < count; i++)
        {
            float left = gap + i * (width + gap);
            CreateBdCard(content, "Stage_" + i, definition.items[i], new Vector2(left, yMin), new Vector2(left + width, yMax),
                titleSize, detailSize, titleMin, detailMin);
            if (i < count - 1)
            {
                float x = left + width + gap * 0.50f;
                CreateLine(content, "ArrowLine_" + i, new Vector2(x - gap * 0.30f, 0.52f), new Vector2(x + gap * 0.30f, 0.52f), BdCyan, 7f);
                CreateBdArrowHead(content, "ArrowHead_" + i, new Vector2(x - gap * 0.30f, 0.52f), new Vector2(x + gap * 0.30f, 0.52f), BdCyan);
            }
        }

        if (definition.stepId == "bigdata_evaluation_honest")
        {
            float crossValidationX = gap + 1 * (width + gap) + width * 0.5f;
            float heldOutTestX = gap + 2 * (width + gap) + width * 0.5f;
            const float blockedY = 0.15f;
            CreateLine(content, "NoTestFeedback", new Vector2(crossValidationX, blockedY), new Vector2(heldOutTestX, blockedY), BdRed, 5f);
            Vector2 crossCenter = new Vector2((crossValidationX + heldOutTestX) * 0.5f, blockedY);
            CreateLine(content, "NoTestFeedbackCrossA", crossCenter + new Vector2(-0.018f, -0.035f), crossCenter + new Vector2(0.018f, 0.035f), BdRed, 6f);
            CreateLine(content, "NoTestFeedbackCrossB", crossCenter + new Vector2(-0.018f, 0.035f), crossCenter + new Vector2(0.018f, -0.035f), BdRed, 6f);
            TMP_Text blockedLabel = CreateText(content, "NoTestFeedbackLabel", "TEST MUST NOT TUNE MODEL",
                new Vector2(crossValidationX - 0.08f, 0.02f), new Vector2(heldOutTestX + 0.08f, 0.14f), 18, TextAlignmentOptions.Center);
            blockedLabel.fontSizeMin = 13f;
            blockedLabel.fontStyle = FontStyles.Bold;
            blockedLabel.color = BdRed;
        }
        else if (definition.stepId == "bigdata_regression_xgboost")
        {
            CreateBdFeedbackLoop(content, gap, width, 3, 1, yMin, "UPDATE -> RESIDUAL -> NEXT TREE");
        }
        else if (definition.stepId == "bigdata_pipeline_deploy_monitor")
        {
            CreateBdFeedbackLoop(content, gap, width, 3, 0, yMin, "FAIL -> RETRAIN -> EVALUATE");
        }
    }

    private static void BuildBdSparkIterationFlow(RectTransform content, BdScreen definition)
    {
        Vector2 topMin = new Vector2(0f, 0.56f);
        Vector2 topMax = new Vector2(0f, 0.89f);
        Vector2 bottomMin = new Vector2(0f, 0.07f);
        Vector2 bottomMax = new Vector2(0f, 0.42f);

        CreateBdCard(content, "PersistentStorage", definition.items[0],
            new Vector2(0.025f, topMin.y), new Vector2(0.285f, topMax.y), 30, 30, 30f, 30f, 0.58f, 0.56f);
        CreateBdCard(content, "PrepareOnce", definition.items[1],
            new Vector2(0.37f, topMin.y), new Vector2(0.63f, topMax.y), 30, 30, 30f, 30f, 0.58f, 0.56f);
        CreateBdCard(content, "CachedPartitions", definition.items[2],
            new Vector2(0.715f, topMin.y), new Vector2(0.975f, topMax.y), 30, 30, 30f, 30f, 0.58f, 0.56f);
        CreateBdCard(content, "RepeatedPass", definition.items[3],
            new Vector2(0.715f, bottomMin.y), new Vector2(0.975f, bottomMax.y), 30, 30, 30f, 30f, 0.62f, 0.60f);
        CreateBdCard(content, "SavedResult", definition.items[4],
            new Vector2(0.025f, bottomMin.y), new Vector2(0.285f, bottomMax.y), 30, 30, 30f, 30f, 0.62f, 0.60f);

        RectTransform decision = CreatePanel(content, "StopCondition",
            new Vector2(0.37f, bottomMin.y), new Vector2(0.63f, bottomMax.y), new Color(0.12f, 0.15f, 0.20f, 0.98f));
        TMP_Text decisionText = CreateText(decision, "Text",
            "STOP CONDITION?\nConverged or iteration limit reached?",
            new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f), 30, TextAlignmentOptions.Center);
        decisionText.fontSizeMin = 30f;
        decisionText.fontStyle = FontStyles.Bold;
        decisionText.color = new Color(1f, 0.87f, 0.45f, 1f);

        CreateLine(content, "StorageToPrepare", new Vector2(0.285f, 0.725f), new Vector2(0.37f, 0.725f), BdCyan, 7f);
        CreateBdArrowHead(content, "StorageToPrepareHead", new Vector2(0.285f, 0.725f), new Vector2(0.37f, 0.725f), BdCyan, 24f);
        CreateLine(content, "PrepareToCache", new Vector2(0.63f, 0.725f), new Vector2(0.715f, 0.725f), BdCyan, 7f);
        CreateBdArrowHead(content, "PrepareToCacheHead", new Vector2(0.63f, 0.725f), new Vector2(0.715f, 0.725f), BdCyan, 24f);
        CreateLine(content, "CacheToPass", new Vector2(0.845f, 0.56f), new Vector2(0.845f, 0.42f), BdPurple, 7f);
        CreateBdArrowHead(content, "CacheToPassHead", new Vector2(0.845f, 0.56f), new Vector2(0.845f, 0.42f), BdPurple, 24f);
        CreateLine(content, "PassToDecision", new Vector2(0.715f, 0.245f), new Vector2(0.63f, 0.245f), BdOrange, 7f);
        CreateBdArrowHead(content, "PassToDecisionHead", new Vector2(0.715f, 0.245f), new Vector2(0.63f, 0.245f), BdOrange, 24f);
        CreateLine(content, "DecisionToSave", new Vector2(0.37f, 0.245f), new Vector2(0.285f, 0.245f), BdGreen, 7f);
        CreateBdArrowHead(content, "DecisionToSaveHead", new Vector2(0.37f, 0.245f), new Vector2(0.285f, 0.245f), BdGreen, 24f);

        TMP_Text readLabel = CreateText(content, "ReadCacheLabel", "CACHE -> EACH PASS",
            new Vector2(0.70f, 0.445f), new Vector2(0.99f, 0.555f), 30, TextAlignmentOptions.Center);
        readLabel.fontSizeMin = 30f;
        readLabel.fontStyle = FontStyles.Bold;
        readLabel.color = new Color(0.80f, 0.66f, 1f, 1f);
        TMP_Text yesLabel = CreateText(content, "StopYesLabel", "YES -> SAVE",
            new Vector2(0.20f, 0.435f), new Vector2(0.42f, 0.545f), 30, TextAlignmentOptions.Center);
        yesLabel.fontSizeMin = 30f;
        yesLabel.fontStyle = FontStyles.Bold;
        yesLabel.color = new Color(0.55f, 0.95f, 0.72f, 1f);

        Color loopColor = new Color(1f, 0.55f, 0.30f, 1f);
        CreateLine(content, "NotConvergedUp", new Vector2(0.63f, 0.35f), new Vector2(0.67f, 0.35f), loopColor, 7f);
        CreateLine(content, "NotConvergedRise", new Vector2(0.67f, 0.35f), new Vector2(0.67f, 0.95f), loopColor, 7f);
        CreateLine(content, "NotConvergedAcross", new Vector2(0.67f, 0.95f), new Vector2(0.845f, 0.95f), loopColor, 7f);
        CreateLine(content, "NotConvergedToCache", new Vector2(0.845f, 0.95f), new Vector2(0.845f, 0.89f), loopColor, 7f);
        CreateBdArrowHead(content, "NotConvergedToCacheHead", new Vector2(0.845f, 0.95f), new Vector2(0.845f, 0.89f), loopColor, 24f);
        TMP_Text loopLabel = CreateText(content, "NotConvergedLabel", "NO -> NEXT PASS\nREUSE THE CACHE",
            new Vector2(0.34f, 0.885f), new Vector2(0.65f, 0.995f), 30, TextAlignmentOptions.Center);
        loopLabel.fontSizeMin = 30f;
        loopLabel.fontStyle = FontStyles.Bold;
        loopLabel.color = loopColor;
    }

    private static void BuildBdHonestEvaluationFlow(RectTransform content, BdScreen definition)
    {
        Vector2[] mins =
        {
            new Vector2(0.035f, 0.59f),
            new Vector2(0.535f, 0.59f),
            new Vector2(0.535f, 0.05f),
            new Vector2(0.035f, 0.05f),
        };
        Vector2[] maxs =
        {
            new Vector2(0.465f, 0.95f),
            new Vector2(0.965f, 0.95f),
            new Vector2(0.965f, 0.41f),
            new Vector2(0.465f, 0.41f),
        };

        CreateLine(content, "DevelopToValidation", new Vector2(0.465f, 0.77f), new Vector2(0.535f, 0.77f), BdCyan, 7f);
        CreateBdArrowHead(content, "DevelopToValidationHead", new Vector2(0.465f, 0.77f), new Vector2(0.535f, 0.77f), BdCyan, 24f);

        CreateLine(content, "ValidationToTest", new Vector2(0.75f, 0.59f), new Vector2(0.75f, 0.41f), BdGreen, 7f);
        CreateBdArrowHead(content, "ValidationToTestHead", new Vector2(0.75f, 0.59f), new Vector2(0.75f, 0.41f), BdGreen, 24f);

        CreateLine(content, "TestToDeployment", new Vector2(0.535f, 0.23f), new Vector2(0.465f, 0.23f), BdCyan, 7f);
        CreateBdArrowHead(content, "TestToDeploymentHead", new Vector2(0.535f, 0.23f), new Vector2(0.465f, 0.23f), BdCyan, 24f);

        TMP_Text lockLabel = CreateText(content, "LockBeforeTest", "FREEZE -> TEST ONCE",
            new Vector2(0.47f, 0.425f), new Vector2(0.735f, 0.575f), 30, TextAlignmentOptions.Center);
        lockLabel.fontSizeMin = 30f;
        lockLabel.fontStyle = FontStyles.Bold;
        lockLabel.color = new Color(0.55f, 0.95f, 0.72f, 1f);

        for (int i = 0; i < definition.items.Length; i++)
        {
            CreateBdCard(content, "HonestStage_" + i, definition.items[i], mins[i], maxs[i],
                32, 30, 30f, 30f, 0.72f, 0.68f);
        }

        RectTransform forbidden = CreatePanel(content, "ForbiddenFeedback",
            new Vector2(0.035f, 0.43f), new Vector2(0.45f, 0.57f), new Color(0.55f, 0.025f, 0.045f, 1f));
        TMP_Text forbiddenText = CreateText(forbidden, "Text", "FORBIDDEN\nTEST -> TUNING",
            new Vector2(0.23f, 0.04f), new Vector2(0.98f, 0.96f), 30, TextAlignmentOptions.Center);
        forbiddenText.fontSizeMin = 30f;
        forbiddenText.fontStyle = FontStyles.Bold;
        forbiddenText.color = Color.white;

        CreateLine(content, "ForbiddenBadgeCrossA", new Vector2(0.065f, 0.455f), new Vector2(0.135f, 0.545f), Color.white, 9f);
        CreateLine(content, "ForbiddenBadgeCrossB", new Vector2(0.065f, 0.545f), new Vector2(0.135f, 0.455f), Color.white, 9f);

        CreateLine(content, "ForbiddenTestFeedbackOut", new Vector2(0.965f, 0.23f), new Vector2(0.985f, 0.23f), BdRed, 8f);
        CreateLine(content, "ForbiddenTestFeedbackReturn", new Vector2(0.985f, 0.23f), new Vector2(0.985f, 0.77f), BdRed, 8f);
        CreateLine(content, "ForbiddenTestFeedbackIntoTuning", new Vector2(0.985f, 0.77f), new Vector2(0.965f, 0.77f), BdRed, 8f);
        CreateBdArrowHead(content, "ForbiddenTestFeedbackHead", new Vector2(0.985f, 0.77f), new Vector2(0.965f, 0.77f), BdRed, 24f);
        CreateLine(content, "ForbiddenPathCrossA", new Vector2(0.965f, 0.46f), new Vector2(0.995f, 0.54f), Color.white, 10f);
        CreateLine(content, "ForbiddenPathCrossB", new Vector2(0.965f, 0.54f), new Vector2(0.995f, 0.46f), Color.white, 10f);
        TMP_Text blockedPathLabel = CreateText(content, "ForbiddenPathLabel", "BLOCKED\nTEST -> TUNING",
            new Vector2(0.745f, 0.425f), new Vector2(0.96f, 0.575f), 30, TextAlignmentOptions.Center);
        blockedPathLabel.fontSizeMin = 30f;
        blockedPathLabel.fontStyle = FontStyles.Bold;
        blockedPathLabel.color = new Color(1f, 0.46f, 0.48f, 1f);
    }

    private static void BuildBdDeployMonitorFlow(RectTransform content, BdScreen definition)
    {
        if (definition.items == null || definition.items.Length < 5)
        {
            BuildBdCards(content, definition);
            return;
        }

        Vector2[] mins =
        {
            new Vector2(0.04f, 0.59f),
            new Vector2(0.56f, 0.59f),
            new Vector2(0.71f, 0.08f),
            new Vector2(0.375f, 0.08f),
            new Vector2(0.04f, 0.08f),
        };
        Vector2[] maxs =
        {
            new Vector2(0.44f, 0.92f),
            new Vector2(0.96f, 0.92f),
            new Vector2(0.96f, 0.42f),
            new Vector2(0.625f, 0.42f),
            new Vector2(0.29f, 0.42f),
        };

        CreateLine(content, "DeployToMonitor", new Vector2(0.44f, 0.755f), new Vector2(0.56f, 0.755f), BdCyan, 7f);
        CreateBdArrowHead(content, "DeployToMonitorHead", new Vector2(0.44f, 0.755f), new Vector2(0.56f, 0.755f), BdCyan, 24f);
        CreateLine(content, "MonitorToInvestigate", new Vector2(0.835f, 0.59f), new Vector2(0.835f, 0.42f), BdRed, 7f);
        CreateBdArrowHead(content, "MonitorToInvestigateHead", new Vector2(0.835f, 0.59f), new Vector2(0.835f, 0.42f), BdRed, 24f);
        CreateLine(content, "InvestigateToUpdate", new Vector2(0.71f, 0.25f), new Vector2(0.625f, 0.25f), BdOrange, 7f);
        CreateBdArrowHead(content, "InvestigateToUpdateHead", new Vector2(0.71f, 0.25f), new Vector2(0.625f, 0.25f), BdOrange, 24f);
        CreateLine(content, "UpdateToEvaluateAgain", new Vector2(0.375f, 0.25f), new Vector2(0.29f, 0.25f), BdPurple, 7f);
        CreateBdArrowHead(content, "UpdateToEvaluateAgainHead", new Vector2(0.375f, 0.25f), new Vector2(0.29f, 0.25f), BdPurple, 24f);
        CreateLine(content, "EvaluateAgainToDeploy", new Vector2(0.165f, 0.42f), new Vector2(0.165f, 0.59f), BdGreen, 7f);
        CreateBdArrowHead(content, "EvaluateAgainToDeployHead", new Vector2(0.165f, 0.42f), new Vector2(0.165f, 0.59f), BdGreen, 24f);

        TMP_Text redeploy = CreateText(
            content,
            "RedeployLabel",
            "PASS: REDEPLOY",
            new Vector2(0.04f, 0.445f),
            new Vector2(0.44f, 0.565f),
            30,
            TextAlignmentOptions.Center);
        redeploy.fontSizeMin = 30f;
        redeploy.fontStyle = FontStyles.Bold;
        redeploy.color = new Color(0.55f, 0.95f, 0.72f, 1f);

        TMP_Text decline = CreateText(
            content,
            "PerformanceDeclineLabel",
            "PERFORMANCE DECLINES",
            new Vector2(0.56f, 0.445f),
            new Vector2(0.96f, 0.565f),
            30,
            TextAlignmentOptions.Center);
        decline.fontSizeMin = 30f;
        decline.fontStyle = FontStyles.Bold;
        decline.color = new Color(1f, 0.48f, 0.46f, 1f);

        for (int i = 0; i < 5; i++)
        {
            bool isMainStage = i < 2;
            CreateBdCard(
                content,
                "DeployMonitorStage_" + i,
                definition.items[i],
                mins[i],
                maxs[i],
                isMainStage ? 34 : 30,
                30,
                30f,
                30f,
                isMainStage ? 0.64f : 0.60f,
                isMainStage ? 0.61f : 0.57f);
        }
    }

    private static void BuildBdBoostingFlow(RectTransform content, BdScreen definition)
    {
        Vector2[] mins =
        {
            new Vector2(0.035f, 0.55f), new Vector2(0.535f, 0.55f),
            new Vector2(0.535f, 0.08f), new Vector2(0.035f, 0.08f),
        };
        Vector2[] maxs =
        {
            new Vector2(0.465f, 0.94f), new Vector2(0.965f, 0.94f),
            new Vector2(0.965f, 0.45f), new Vector2(0.465f, 0.45f),
        };

        CreateLine(content, "InitialToFirstTree", new Vector2(0.465f, 0.745f), new Vector2(0.535f, 0.745f), BdRed, 7f);
        CreateBdArrowHead(content, "InitialToFirstTreeHead", new Vector2(0.465f, 0.745f), new Vector2(0.535f, 0.745f), BdRed, 24f);
        CreateLine(content, "FirstToLaterTrees", new Vector2(0.75f, 0.55f), new Vector2(0.75f, 0.45f), BdOrange, 7f);
        CreateBdArrowHead(content, "FirstToLaterTreesHead", new Vector2(0.75f, 0.55f), new Vector2(0.75f, 0.45f), BdOrange, 24f);
        CreateLine(content, "LaterToEnsemble", new Vector2(0.535f, 0.265f), new Vector2(0.465f, 0.265f), BdGreen, 7f);
        CreateBdArrowHead(content, "LaterToEnsembleHead", new Vector2(0.535f, 0.265f), new Vector2(0.465f, 0.265f), BdGreen, 24f);

        TMP_Text upperMeaning = CreateText(content, "FirstCorrectionMeaning", "ERROR -> FIRST CORRECTION",
            new Vector2(0.055f, 0.455f), new Vector2(0.47f, 0.545f), 30, TextAlignmentOptions.Center);
        upperMeaning.fontStyle = FontStyles.Bold;
        upperMeaning.color = new Color(1f, 0.63f, 0.42f, 1f);
        TMP_Text lowerMeaning = CreateText(content, "LaterCorrectionMeaning", "CORRECTIONS -> PREDICTION",
            new Vector2(0.53f, 0.455f), new Vector2(0.95f, 0.545f), 30, TextAlignmentOptions.Center);
        lowerMeaning.fontStyle = FontStyles.Bold;
        lowerMeaning.color = new Color(0.62f, 0.94f, 0.74f, 1f);

        for (int i = 0; i < definition.items.Length; i++)
        {
            CreateBdCard(content, "BoostingStage_" + i, definition.items[i], mins[i], maxs[i],
                32, 30, 30f, 30f, 0.74f, 0.72f);
        }
    }

    private static void BuildBdArchitectureGrid(RectTransform content, BdScreen definition)
    {
        Vector2[] mins =
        {
            new Vector2(0.025f, 0.57f), new Vector2(0.35f, 0.57f), new Vector2(0.675f, 0.57f),
            new Vector2(0.675f, 0.08f), new Vector2(0.35f, 0.08f), new Vector2(0.025f, 0.08f),
        };
        Vector2[] maxs =
        {
            new Vector2(0.325f, 0.94f), new Vector2(0.65f, 0.94f), new Vector2(0.975f, 0.94f),
            new Vector2(0.975f, 0.45f), new Vector2(0.65f, 0.45f), new Vector2(0.325f, 0.45f),
        };

        CreateLine(content, "SourcesToStorage", new Vector2(0.325f, 0.755f), new Vector2(0.35f, 0.755f), BdCyan, 7f);
        CreateBdArrowHead(content, "SourcesToStorageHead", new Vector2(0.325f, 0.755f), new Vector2(0.35f, 0.755f), BdCyan, 22f);
        CreateLine(content, "StorageToProcessing", new Vector2(0.65f, 0.755f), new Vector2(0.675f, 0.755f), BdCyan, 7f);
        CreateBdArrowHead(content, "StorageToProcessingHead", new Vector2(0.65f, 0.755f), new Vector2(0.675f, 0.755f), BdCyan, 22f);
        CreateLine(content, "ProcessingToServing", new Vector2(0.825f, 0.57f), new Vector2(0.825f, 0.45f), BdOrange, 7f);
        CreateBdArrowHead(content, "ProcessingToServingHead", new Vector2(0.825f, 0.57f), new Vector2(0.825f, 0.45f), BdOrange, 22f);
        CreateLine(content, "ServingToModel", new Vector2(0.675f, 0.265f), new Vector2(0.65f, 0.265f), BdGreen, 7f);
        CreateBdArrowHead(content, "ServingToModelHead", new Vector2(0.675f, 0.265f), new Vector2(0.65f, 0.265f), BdGreen, 22f);
        CreateLine(content, "ModelToAction", new Vector2(0.35f, 0.265f), new Vector2(0.325f, 0.265f), BdRed, 7f);
        CreateBdArrowHead(content, "ModelToActionHead", new Vector2(0.35f, 0.265f), new Vector2(0.325f, 0.265f), BdRed, 22f);

        for (int i = 0; i < definition.items.Length; i++)
        {
            CreateBdCard(content, "ArchitectureStage_" + i, definition.items[i], mins[i], maxs[i],
                32, 30, 30f, 30f, 0.72f, 0.68f);
        }
    }

    private static void CreateBdFeedbackLoop(RectTransform content, float gap, float width, int fromIndex, int targetIndex, float cardBottom, string label)
    {
        float fromX = gap + fromIndex * (width + gap) + width * 0.5f;
        float targetX = gap + targetIndex * (width + gap) + width * 0.5f;
        const float loopY = 0.14f;
        CreateLine(content, "FeedbackDown", new Vector2(fromX, cardBottom), new Vector2(fromX, loopY), BdYellow, 4f);
        CreateLine(content, "FeedbackAcross", new Vector2(fromX, loopY), new Vector2(targetX, loopY), BdYellow, 4f);
        CreateLine(content, "FeedbackUp", new Vector2(targetX, loopY), new Vector2(targetX, cardBottom), BdYellow, 4f);
        CreateBdArrowHead(content, "FeedbackTarget", new Vector2(targetX, loopY), new Vector2(targetX, cardBottom), BdYellow, 24f);
        float left = Mathf.Max(0.05f, Mathf.Min(fromX, targetX) - 0.12f);
        float right = Mathf.Min(0.95f, Mathf.Max(fromX, targetX) + 0.12f);
        TMP_Text text = CreateText(content, "FeedbackLabel", label, new Vector2(left, 0.035f), new Vector2(right, 0.125f), 19, TextAlignmentOptions.Center);
        text.fontSizeMin = 14f;
        text.color = new Color(1f, 0.85f, 0.38f, 1f);
    }

    private static void BuildBdSafeSplitFlow(RectTransform content, BdScreen definition)
    {
        if (definition.items == null || definition.items.Length < 4)
        {
            BuildBdCards(content, definition);
            return;
        }

        float[] lefts = { 0.02f, 0.27f, 0.52f, 0.77f };
        const float cardWidth = 0.21f;
        const float lineY = 0.67f;

        for (int i = 0; i < 3; i++)
        {
            float from = lefts[i] + cardWidth;
            float to = lefts[i + 1];
            Color color = i == 2 ? BdGreen : BdCyan;
            CreateLine(content, "ModelingForward_" + i, new Vector2(from, lineY), new Vector2(to, lineY), color, 7f);
            CreateBdArrowHead(content, "ModelingForwardHead_" + i, new Vector2(from, lineY), new Vector2(to, lineY), color, 24f);
        }

        for (int i = 0; i < 4; i++)
        {
            CreateBdCard(
                content,
                "ModelingStage_" + (i + 4),
                definition.items[i],
                new Vector2(lefts[i], 0.42f),
                new Vector2(lefts[i] + cardWidth, 0.92f),
                32,
                30,
                30f,
                30f,
                0.68f,
                0.65f);
        }

        CreateLine(content, "ImproveLoopDown", new Vector2(0.70f, 0.42f), new Vector2(0.70f, 0.32f), BdOrange, 7f);
        CreateLine(content, "ImproveLoopAcross", new Vector2(0.70f, 0.32f), new Vector2(0.55f, 0.32f), BdOrange, 7f);
        CreateLine(content, "ImproveLoopUp", new Vector2(0.55f, 0.32f), new Vector2(0.55f, 0.42f), BdOrange, 7f);
        CreateBdArrowHead(content, "ImproveLoopHead", new Vector2(0.55f, 0.32f), new Vector2(0.55f, 0.42f), BdOrange, 24f);

        RectTransform development = CreatePanel(
            content,
            "DevelopmentDataLoop",
            new Vector2(0.45f, 0.08f),
            new Vector2(0.72f, 0.30f),
            new Color(0.23f, 0.12f, 0.035f, 0.98f));
        TMP_Text developmentText = CreateText(
            development,
            "Text",
            "DEVELOPMENT DATA\nTRAIN + IMPROVE",
            new Vector2(0.05f, 0.06f),
            new Vector2(0.95f, 0.94f),
            30,
            TextAlignmentOptions.Center);
        developmentText.fontSizeMin = 30f;
        developmentText.fontStyle = FontStyles.Bold;
        developmentText.color = new Color(1f, 0.65f, 0.34f, 1f);

        RectTransform testData = CreatePanel(
            content,
            "SeparateTestData",
            new Vector2(0.74f, 0.08f),
            new Vector2(0.99f, 0.30f),
            new Color(0.12f, 0.075f, 0.24f, 0.98f));
        TMP_Text testText = CreateText(
            testData,
            "Text",
            "UNSEEN TEST DATA\nEVALUATE ONLY",
            new Vector2(0.05f, 0.06f),
            new Vector2(0.95f, 0.94f),
            30,
            TextAlignmentOptions.Center);
        testText.fontSizeMin = 30f;
        testText.fontStyle = FontStyles.Bold;
        testText.color = new Color(0.80f, 0.70f, 1f, 1f);

        CreateLine(content, "TestDataToEvaluation", new Vector2(0.875f, 0.30f), new Vector2(0.875f, 0.42f), BdPurple, 7f);
        CreateBdArrowHead(content, "TestDataToEvaluationHead", new Vector2(0.875f, 0.30f), new Vector2(0.875f, 0.42f), BdPurple, 24f);
    }

    private static void BuildBdComparison(RectTransform content, BdScreen definition)
    {
        if (definition.stepId == "bigdata_task_comparison")
        {
            BuildBdTaskComparisonCards(content);
            return;
        }

        if (definition.stepId == "bigdata_requirements_measurable")
        {
            BuildBdMeasurableRequirementTable(content, definition);
            return;
        }

        string[] headers = definition.headers != null && definition.headers.Length > 0
            ? definition.headers
            : new[] { "Dimension", "Before", "After" };
        int columns = headers.Length;
        float[] weights = new float[columns];
        float totalWeight = 0f;
        for (int i = 0; i < columns; i++)
        {
            weights[i] = i == 0 ? 0.85f : 1.35f;
            totalWeight += weights[i];
        }

        float gap = 0.006f;
        float available = 1f - gap * (columns + 1);
        float headerBottom = 0.82f;
        float x = gap;
        for (int column = 0; column < columns; column++)
        {
            float width = available * weights[column] / totalWeight;
            RectTransform cell = CreatePanel(content, "Header_" + column, new Vector2(x, headerBottom), new Vector2(x + width, 0.99f), new Color(0.07f, 0.22f, 0.30f, 0.98f));
            TMP_Text text = CreateText(cell, "Text", headers[column], new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), 28, TextAlignmentOptions.Center);
            text.fontSizeMin = 23f;
            text.fontStyle = FontStyles.Bold;
            x += width + gap;
        }

        int rowCount = definition.items == null ? 0 : definition.items.Length;
        float rowHeight = (headerBottom - gap * (rowCount + 1)) / Mathf.Max(1, rowCount);
        for (int row = 0; row < rowCount; row++)
        {
            string[] values = definition.items[row].detail.Split(new[] { "||" }, StringSplitOptions.None);
            float top = headerBottom - gap - row * (rowHeight + gap);
            float bottom = top - rowHeight;
            x = gap;
            for (int column = 0; column < columns; column++)
            {
                float width = available * weights[column] / totalWeight;
                Color baseColor = definition.items[row].accent;
                Color color = column == 0 ? new Color(baseColor.r, baseColor.g, baseColor.b, 0.82f) : BdPanelLight;
                RectTransform cell = CreatePanel(content, $"Row_{row}_Cell_{column}", new Vector2(x, bottom), new Vector2(x + width, top), color);
                string value = column == 0 ? definition.items[row].title : (column - 1 < values.Length ? values[column - 1] : string.Empty);
                TMP_Text text = CreateText(cell, "Text", value, new Vector2(0.04f, 0.07f), new Vector2(0.96f, 0.93f), 26, TextAlignmentOptions.Center);
                text.fontSizeMin = 19f;
                if (column == 0) text.fontStyle = FontStyles.Bold;
                x += width + gap;
            }
        }
    }

    private static void BuildBdMeasurableRequirementTable(RectTransform content, BdScreen definition)
    {
        string[] headers = definition.headers != null && definition.headers.Length == 3
            ? definition.headers
            : new[] { "FIELD", "REQUIRED VALUE", "PASS / FAIL CHECK" };
        float[] weights = { 0.75f, 1.45f, 1.05f };
        float totalWeight = weights[0] + weights[1] + weights[2];
        float gap = 0.006f;
        float available = 1f - gap * 4f;
        float headerBottom = 0.84f;
        float x = gap;

        for (int column = 0; column < 3; column++)
        {
            float width = available * weights[column] / totalWeight;
            RectTransform cell = CreatePanel(content, "RequirementHeader_" + column,
                new Vector2(x, headerBottom), new Vector2(x + width, 0.99f),
                new Color(0.07f, 0.22f, 0.30f, 0.98f));
            TMP_Text headerText = CreateText(cell, "Text", headers[column],
                new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f),
                30, TextAlignmentOptions.Center);
            headerText.fontSizeMin = 30f;
            headerText.fontStyle = FontStyles.Bold;
            x += width + gap;
        }

        int rowCount = definition.items == null ? 0 : definition.items.Length;
        float rowHeight = (headerBottom - gap * (rowCount + 1)) / Mathf.Max(1, rowCount);
        for (int row = 0; row < rowCount; row++)
        {
            string[] values = definition.items[row].detail.Split(new[] { "||" }, StringSplitOptions.None);
            float top = headerBottom - gap - row * (rowHeight + gap);
            float bottom = top - rowHeight;
            x = gap;

            for (int column = 0; column < 3; column++)
            {
                float width = available * weights[column] / totalWeight;
                Color panelColor = column == 0
                    ? new Color(0.05f, 0.25f, 0.34f, 0.98f)
                    : row == 2
                        ? new Color(0.05f, 0.20f, 0.16f, 0.98f)
                        : BdPanelLight;
                RectTransform cell = CreatePanel(content, $"RequirementRow_{row}_Cell_{column}",
                    new Vector2(x, bottom), new Vector2(x + width, top), panelColor);
                string value = column == 0
                    ? definition.items[row].title
                    : column - 1 < values.Length ? values[column - 1] : string.Empty;
                TMP_Text cellText = CreateText(cell, "Text", value,
                    new Vector2(0.045f, 0.07f), new Vector2(0.955f, 0.93f),
                    30, column == 0 ? TextAlignmentOptions.Center : TextAlignmentOptions.Left);
                cellText.fontSizeMin = 30f;
                if (column == 0 || row == 2)
                {
                    cellText.fontStyle = FontStyles.Bold;
                }
                x += width + gap;
            }
        }
    }

    private static void BuildBdTaskComparisonCards(RectTransform content)
    {
        BdItem[] tasks =
        {
            Bdi("Regression",
                "QUESTION: how much?\nOUTPUT: continuous numeric value\nTRAINING: one numeric target per row\nMETHODS: Linear Regression, Random Forest, XGBoost\nEVIDENCE: mean absolute error, root mean squared error, coefficient of determination",
                BdCyan),
            Bdi("Classification",
                "QUESTION: which known category?\nOUTPUT: class label or probability\nTRAINING: one known class label per row\nMETHODS: Logistic Regression, Random Forest, XGBoost\nEVIDENCE: precision, recall, F1 score, confusion matrix",
                BdOrange),
            Bdi("Clustering",
                "QUESTION: which records are similar?\nOUTPUT: discovered cluster identifier\nTRAINING: no target label\nMETHOD: K-Means clustering\nEVIDENCE: silhouette score, stability, domain review",
                BdPurple),
        };
        float[] lefts = { 0.02f, 0.345f, 0.67f };
        for (int i = 0; i < tasks.Length; i++)
        {
            CreateBdCard(content, "TaskCard_" + i, tasks[i],
                new Vector2(lefts[i], 0.04f), new Vector2(lefts[i] + 0.31f, 0.96f),
                34, 30, 30f, 30f, 0.84f, 0.81f);
        }
    }

    private static void BuildBdNetwork(RectTransform content, BdScreen definition)
    {
        if (definition.stepId == "bigdata_graph_model")
        {
            BuildBdGraphModel(content, definition);
            return;
        }
        if (definition.stepId == "bigdata_graph_use_cases")
        {
            BuildBdGraphImpact(content, definition);
            return;
        }

        int count = definition.items == null ? 0 : definition.items.Length;
        Vector2[] positions =
        {
            new Vector2(0.50f, 0.76f),
            new Vector2(0.18f, 0.24f),
            new Vector2(0.50f, 0.24f),
            new Vector2(0.82f, 0.24f),
            new Vector2(0.78f, 0.72f),
            new Vector2(0.22f, 0.72f),
        };
        for (int i = 1; i < count; i++)
        {
            CreateLine(content, "Edge_0_" + i, positions[0], positions[i], new Color(0.20f, 0.75f, 0.92f, 0.72f), 6f);
            Vector2 visibleTarget = Vector2.Lerp(positions[0], positions[i], 0.78f);
            CreateBdArrowHead(content, "EdgeDirection_0_" + i, positions[0], visibleTarget, BdCyan, 24f);
        }
        for (int i = 0; i < count; i++)
        {
            Vector2 p = positions[Mathf.Min(i, positions.Length - 1)];
            float w = i == 0 ? 0.28f : 0.27f;
            float h = 0.32f;
            CreateBdCard(content, "Node_" + i, definition.items[i],
                new Vector2(p.x - w * 0.5f, p.y - h * 0.5f), new Vector2(p.x + w * 0.5f, p.y + h * 0.5f),
                32, 30, 30f, 30f, 0.76f, 0.74f);
        }
    }

    private static void BuildBdGraphModel(RectTransform content, BdScreen definition)
    {
        if (definition.items == null || definition.items.Length < 4)
        {
            BuildBdCards(content, definition);
            return;
        }

        float[] lefts = { 0.02f, 0.27f, 0.52f, 0.77f };
        string[] relationships = { "SUPPLIES", "USED_IN", "PROCESSED_BY" };
        const float nodeWidth = 0.21f;
        const float lineY = 0.49f;

        for (int i = 0; i < relationships.Length; i++)
        {
            float from = lefts[i] + nodeWidth;
            float to = lefts[i + 1];
            float centerX = (from + to) * 0.5f;
            Color relationshipColor = i == 0 ? BdOrange : BdYellow;
            CreateLine(content, "RelationshipLine_" + i, new Vector2(from, lineY), new Vector2(to, lineY), relationshipColor, 8f);
            CreateBdArrowHead(content, "RelationshipDirection_" + i, new Vector2(from, lineY), new Vector2(to, lineY), relationshipColor, 26f);
            CreateLine(
                content,
                "RelationshipLabelGuide_" + i,
                new Vector2(centerX, 0.84f),
                new Vector2(centerX, lineY + 0.035f),
                relationshipColor,
                i == 0 ? 5f : 4f);
        }

        for (int i = 0; i < 4; i++)
        {
            CreateBdGraphNode(
                content,
                "GraphNode_" + i,
                "NODE",
                definition.items[i],
                new Vector2(lefts[i], 0.275f),
                new Vector2(lefts[i] + nodeWidth, 0.68f),
                true);
        }

        for (int i = 0; i < relationships.Length; i++)
        {
            float from = lefts[i] + nodeWidth;
            float to = lefts[i + 1];
            float centerX = (from + to) * 0.5f;
            CreateBdGraphModelRelationshipLabel(
                content,
                "RelationshipLabel_" + i,
                relationships[i],
                centerX,
                i == 0 ? BdOrange : BdYellow);
        }

        float suppliesCenterX = (lefts[0] + nodeWidth + lefts[1]) * 0.5f;
        RectTransform suppliesProperty = CreatePanel(
            content,
            "SuppliesRelationshipProperty",
            new Vector2(suppliesCenterX - 0.12f, 0.70f),
            new Vector2(suppliesCenterX + 0.12f, 0.81f),
            new Color(0.23f, 0.12f, 0.035f, 0.99f));
        TMP_Text suppliesPropertyText = CreateText(
            suppliesProperty,
            "Text",
            "quantity = 120",
            new Vector2(0.04f, 0.08f),
            new Vector2(0.96f, 0.92f),
            30,
            TextAlignmentOptions.Center);
        suppliesPropertyText.fontSizeMin = 30f;
        suppliesPropertyText.fontStyle = FontStyles.Bold;
        suppliesPropertyText.color = new Color(1f, 0.86f, 0.62f, 1f);

        CreateBdGraphInfoPanel(
            content,
            "NodePropertyExplanation",
            "NODE PROPERTY",
            "Supplier.name = Atlas Co.\nStored on the Supplier node.",
            new Vector2(0.02f, 0.04f),
            new Vector2(0.48f, 0.26f),
            BdCyan);
        CreateBdGraphInfoPanel(
            content,
            "RelationshipPropertyExplanation",
            "RELATIONSHIP PROPERTY",
            "SUPPLIES.quantity = 120\nBelongs to the Supplier -> Part edge.",
            new Vector2(0.52f, 0.04f),
            new Vector2(0.98f, 0.26f),
            BdOrange);
    }

    private static void CreateBdGraphModelRelationshipLabel(
        Transform parent,
        string name,
        string label,
        float centerX,
        Color accent)
    {
        float halfWidth = label.Length > 10 ? 0.14f : 0.105f;
        RectTransform panel = CreatePanel(
            parent,
            name,
            new Vector2(centerX - halfWidth, 0.84f),
            new Vector2(centerX + halfWidth, 0.96f),
            new Color(0.04f, 0.105f, 0.14f, 0.99f));
        CreatePanel(panel, "Accent", new Vector2(0f, 0f), new Vector2(1f, 0.08f), accent);
        TMP_Text text = CreateText(
            panel,
            "Text",
            label,
            new Vector2(0.03f, 0.08f),
            new Vector2(0.97f, 0.94f),
            30,
            TextAlignmentOptions.Center);
        text.fontSizeMin = 30f;
        text.fontStyle = FontStyles.Bold;
        text.color = accent;
    }

    private static void BuildBdGraphImpact(RectTransform content, BdScreen definition)
    {
        if (definition.items == null || definition.items.Length < 4)
        {
            BuildBdCards(content, definition);
            return;
        }

        float[] lefts = { 0.03f, 0.38f, 0.73f };
        string[] hopBadges = { "START NODE", "1 HOP", "2 HOPS" };
        const float nodeWidth = 0.24f;
        const float lineY = 0.655f;

        for (int i = 0; i < 2; i++)
        {
            float from = lefts[i] + nodeWidth;
            float to = lefts[i + 1];
            CreateLine(content, "FeedsLine_" + i, new Vector2(from, lineY), new Vector2(to, lineY), BdOrange, 8f);
            CreateBdArrowHead(content, "FeedsDirection_" + i, new Vector2(from, lineY), new Vector2(to, lineY), BdOrange, 26f);
            CreateBdGraphRelationshipLabel(
                content,
                "FeedsLabel_" + i,
                "FEEDS",
                (from + to) * 0.5f,
                new Color(0.23f, 0.12f, 0.035f, 0.98f));
        }

        for (int i = 0; i < 3; i++)
        {
            CreateBdGraphNode(
                content,
                "ImpactNode_" + i,
                hopBadges[i],
                definition.items[i],
                new Vector2(lefts[i], 0.51f),
                new Vector2(lefts[i] + nodeWidth, 0.82f));
        }

        RectTransform result = CreatePanel(
            content,
            "TraversalResult",
            new Vector2(0.08f, 0.37f),
            new Vector2(0.92f, 0.48f),
            new Color(0.045f, 0.17f, 0.22f, 0.98f));
        TMP_Text resultText = CreateText(
            result,
            "Text",
            "TRAVERSAL RESULT: Station B and Station C may be affected.",
            new Vector2(0.03f, 0.08f),
            new Vector2(0.97f, 0.92f),
            30,
            TextAlignmentOptions.Center);
        resultText.fontSizeMin = 30f;
        resultText.fontStyle = FontStyles.Bold;
        resultText.color = new Color(0.72f, 0.93f, 1f, 1f);

        CreateBdGraphInfoPanel(
            content,
            "GraphFitQuestion",
            "GRAPH FIT",
            "Which downstream stations may be affected if Pump A fails?",
            new Vector2(0.03f, 0.04f),
            new Vector2(0.49f, 0.32f),
            BdPurple);
        CreateBdGraphInfoPanel(
            content,
            "NoGraphQuestion",
            "NO GRAPH NEEDED",
            "What is the average value of one sensor?",
            new Vector2(0.51f, 0.04f),
            new Vector2(0.97f, 0.32f),
            BdBlue);
    }

    private static RectTransform CreateBdGraphNode(
        Transform parent,
        string name,
        string badge,
        BdItem item,
        Vector2 min,
        Vector2 max,
        bool showNestedProperty = false)
    {
        RectTransform node = CreatePanel(parent, name, min, max, BdPanelLight);
        CreatePanel(node, "Accent", Vector2.zero, new Vector2(0.025f, 1f), item.accent);

        if (showNestedProperty)
        {
            TMP_Text modelBadgeText = CreateText(
                node,
                "Badge",
                badge,
                new Vector2(0.08f, 0.80f),
                new Vector2(0.94f, 0.97f),
                30,
                TextAlignmentOptions.Left);
            modelBadgeText.fontSizeMin = 30f;
            modelBadgeText.fontStyle = FontStyles.Bold;
            modelBadgeText.color = item.accent;

            TMP_Text modelTitle = CreateText(
                node,
                "Title",
                item.title,
                new Vector2(0.08f, 0.57f),
                new Vector2(0.94f, 0.80f),
                36,
                TextAlignmentOptions.Left);
            modelTitle.fontSizeMin = 30f;
            modelTitle.fontStyle = FontStyles.Bold;
            modelTitle.color = Color.white;

            RectTransform propertyPanel = CreatePanel(
                node,
                "NodeProperty",
                new Vector2(0.06f, 0.04f),
                new Vector2(0.94f, 0.60f),
                new Color(0.035f, 0.11f, 0.15f, 0.98f));
            CreatePanel(propertyPanel, "Accent", Vector2.zero, new Vector2(0.025f, 1f), item.accent);

            TMP_Text propertyBadge = CreateText(
                propertyPanel,
                "PropertyBadge",
                "NODE PROP.",
                new Vector2(0.08f, 0.64f),
                new Vector2(0.95f, 0.94f),
                30,
                TextAlignmentOptions.Left);
            propertyBadge.fontSizeMin = 30f;
            propertyBadge.fontStyle = FontStyles.Bold;
            propertyBadge.color = item.accent;

            TMP_Text propertyValue = CreateText(
                propertyPanel,
                "PropertyValue",
                item.detail,
                new Vector2(0.08f, 0.05f),
                new Vector2(0.95f, 0.62f),
                30,
                TextAlignmentOptions.Left);
            propertyValue.fontSizeMin = 30f;
            propertyValue.color = new Color(0.84f, 0.92f, 0.97f, 1f);
            return node;
        }

        TMP_Text badgeText = CreateText(
            node,
            "Badge",
            badge,
            new Vector2(0.08f, 0.75f),
            new Vector2(0.94f, 0.96f),
            30,
            TextAlignmentOptions.Left);
        badgeText.fontSizeMin = 30f;
        badgeText.fontStyle = FontStyles.Bold;
        badgeText.color = item.accent;

        TMP_Text title = CreateText(
            node,
            "Title",
            item.title,
            new Vector2(0.08f, 0.50f),
            new Vector2(0.94f, 0.75f),
            36,
            TextAlignmentOptions.Left);
        title.fontSizeMin = 30f;
        title.fontStyle = FontStyles.Bold;
        title.color = Color.white;

        TMP_Text detail = CreateText(
            node,
            "Property",
            item.detail,
            new Vector2(0.08f, 0.08f),
            new Vector2(0.94f, 0.50f),
            30,
            TextAlignmentOptions.Left);
        detail.fontSizeMin = 30f;
        detail.color = new Color(0.80f, 0.90f, 0.96f, 1f);
        return node;
    }

    private static void CreateBdGraphRelationshipLabel(
        Transform parent,
        string name,
        string label,
        float centerX,
        Color background)
    {
        float halfWidth = label.Length > 10 ? 0.14f : 0.11f;
        RectTransform panel = CreatePanel(
            parent,
            name,
            new Vector2(centerX - halfWidth, 0.79f),
            new Vector2(centerX + halfWidth, 0.92f),
            background);
        TMP_Text text = CreateText(
            panel,
            "Text",
            label,
            new Vector2(0.03f, 0.06f),
            new Vector2(0.97f, 0.94f),
            30,
            TextAlignmentOptions.Center);
        text.fontSizeMin = 30f;
        text.fontStyle = FontStyles.Bold;
        text.color = new Color(0.72f, 0.93f, 1f, 1f);
    }

    private static RectTransform CreateBdGraphInfoPanel(
        Transform parent,
        string name,
        string titleValue,
        string detailValue,
        Vector2 min,
        Vector2 max,
        Color accent)
    {
        RectTransform panel = CreatePanel(parent, name, min, max, BdPanelLight);
        CreatePanel(panel, "Accent", Vector2.zero, new Vector2(0.02f, 1f), accent);

        TMP_Text title = CreateText(
            panel,
            "Title",
            titleValue,
            new Vector2(0.06f, 0.66f),
            new Vector2(0.95f, 0.94f),
            30,
            TextAlignmentOptions.Left);
        title.fontSizeMin = 30f;
        title.fontStyle = FontStyles.Bold;
        title.color = accent;

        TMP_Text detail = CreateText(
            panel,
            "Detail",
            detailValue,
            new Vector2(0.06f, 0.07f),
            new Vector2(0.95f, 0.63f),
            30,
            TextAlignmentOptions.Left);
        detail.fontSizeMin = 30f;
        detail.color = new Color(0.84f, 0.92f, 0.97f, 1f);
        return panel;
    }

    private static void BuildBdDataTable(RectTransform content, BdScreen definition)
    {
        if (definition.stepId == "bigdata_pipeline_quality")
        {
            BuildBdDataQuality(content, definition);
            return;
        }
        if (definition.stepId == "bigdata_sql_tables")
        {
            BuildBdSqlTables(content);
            return;
        }

        int count = definition.items == null ? 0 : definition.items.Length;
        float gap = 0.012f;
        float rowHeight = (0.96f - gap * (count + 1)) / Mathf.Max(1, count);
        for (int i = 0; i < count; i++)
        {
            float top = 0.98f - gap - i * (rowHeight + gap);
            float bottom = top - rowHeight;
            RectTransform row = CreatePanel(content, "Record_" + i, new Vector2(0.02f, bottom), new Vector2(0.98f, top), i == 0 ? new Color(0.07f, 0.22f, 0.30f, 0.98f) : BdPanelLight);
            CreatePanel(row, "Accent", new Vector2(0f, 0f), new Vector2(0.02f, 1f), definition.items[i].accent);
            TMP_Text title = CreateText(row, "Title", definition.items[i].title, new Vector2(0.04f, 0.08f), new Vector2(0.26f, 0.92f), 28, TextAlignmentOptions.Left);
            title.fontSizeMin = 22f;
            title.fontStyle = FontStyles.Bold;
            TMP_Text detail = CreateText(row, "Detail", definition.items[i].detail.Replace("||", "     "), new Vector2(0.28f, 0.08f), new Vector2(0.97f, 0.92f), 27, TextAlignmentOptions.Left);
            detail.fontSizeMin = 20f;
        }
    }

    private static void BuildBdDataQuality(RectTransform content, BdScreen definition)
    {
        if (definition.items == null || definition.items.Length < 3)
        {
            BuildBdCards(content, definition);
            return;
        }

        Vector2[] mins =
        {
            new Vector2(0.03f, 0.24f),
            new Vector2(0.34f, 0.24f),
            new Vector2(0.73f, 0.24f),
        };
        Vector2[] maxs =
        {
            new Vector2(0.27f, 0.92f),
            new Vector2(0.66f, 0.92f),
            new Vector2(0.97f, 0.92f),
        };

        CreateLine(content, "CollectToClean", new Vector2(0.27f, 0.60f), new Vector2(0.34f, 0.60f), BdCyan, 7f);
        CreateBdArrowHead(content, "CollectToCleanHead", new Vector2(0.27f, 0.60f), new Vector2(0.34f, 0.60f), BdCyan, 24f);
        CreateLine(content, "CleanToStore", new Vector2(0.66f, 0.60f), new Vector2(0.73f, 0.60f), BdGreen, 7f);
        CreateBdArrowHead(content, "CleanToStoreHead", new Vector2(0.66f, 0.60f), new Vector2(0.73f, 0.60f), BdGreen, 24f);

        for (int i = 0; i < 3; i++)
        {
            CreateBdCard(content, "PipelineStage_" + (i + 1), definition.items[i], mins[i], maxs[i],
                32, 30, 30f, 30f, 0.73f, 0.70f);
        }

        RectTransform warning = CreatePanel(
            content,
            "GarbageInGarbageOut",
            new Vector2(0.08f, 0.04f),
            new Vector2(0.92f, 0.18f),
            new Color(0.42f, 0.045f, 0.055f, 0.98f));
        CreatePanel(warning, "Accent", Vector2.zero, new Vector2(0.018f, 1f), BdRed);
        TMP_Text warningText = CreateText(
            warning,
            "Text",
            "GARBAGE IN, GARBAGE OUT  |  Poor-quality data produces unreliable results.",
            new Vector2(0.04f, 0.08f),
            new Vector2(0.96f, 0.92f),
            30,
            TextAlignmentOptions.Center);
        warningText.fontSizeMin = 30f;
        warningText.fontStyle = FontStyles.Bold;
        warningText.color = new Color(1f, 0.78f, 0.76f, 1f);
    }

    private static void BuildBdSqlTables(RectTransform content)
    {
        CreateBdMiniTable(content, "MachinesTable", "Machines table",
            new[] { "machine\nprimary\nkey", "machine type", "line key\nforeign" },
            new[] { new[] { "M-17", "Press", "L2" }, new[] { "M-22", "Oven", "L1" } },
            new Vector2(0.02f, 0.49f), new Vector2(0.47f, 0.96f), BdBlue);
        CreateBdMiniTable(content, "LinesTable", "Lines table",
            new[] { "line key\nprimary", "area" },
            new[] { new[] { "L2", "Packaging" }, new[] { "L1", "Heating" } },
            new Vector2(0.53f, 0.49f), new Vector2(0.98f, 0.96f), BdCyan);

        CreateLine(content, "ForeignKeyJoin", new Vector2(0.47f, 0.64f), new Vector2(0.53f, 0.64f), BdGreen, 6f);
        CreateBdArrowHead(content, "ForeignKeyJoinArrow", new Vector2(0.47f, 0.64f), new Vector2(0.53f, 0.64f), BdGreen, 24f);
        TMP_Text fkLabel = CreateText(content, "ForeignKeyLabel", "Line foreign key -> Line primary key", new Vector2(0.27f, 0.425f), new Vector2(0.73f, 0.49f), 30, TextAlignmentOptions.Center);
        fkLabel.fontSizeMin = 30f;
        fkLabel.color = new Color(0.55f, 0.95f, 0.72f, 1f);

        RectTransform query = CreatePanel(content, "JoinQuery", new Vector2(0.03f, 0.03f), new Vector2(0.69f, 0.44f), BdPanelLight);
        CreatePanel(query, "Accent", new Vector2(0f, 0f), new Vector2(0.018f, 1f), BdOrange);
        TMP_Text queryTitle = CreateText(query, "Title", "Join related rows", new Vector2(0.04f, 0.78f), new Vector2(0.96f, 0.95f), 30, TextAlignmentOptions.Left);
        queryTitle.fontStyle = FontStyles.Bold;
        TMP_Text queryText = CreateText(query, "StructuredQueryLanguage", "SELECT Machines.machine_identifier, Machines.type, Lines.area\nFROM Machines JOIN Lines\nON Machines.line_identifier = Lines.line_identifier\nWHERE Machines.machine_identifier = 'M-17';",
            new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.77f), 30, TextAlignmentOptions.Left);
        queryText.fontSizeMin = 30f;

        BdItem result = Bdi("Exact result", "M-17 | Press | Packaging", BdGreen);
        CreateLine(content, "QueryToResult", new Vector2(0.69f, 0.23f), new Vector2(0.74f, 0.23f), BdGreen, 6f);
        CreateBdArrowHead(content, "QueryToResultArrow", new Vector2(0.69f, 0.23f), new Vector2(0.74f, 0.23f), BdGreen, 24f);
        CreateBdCard(content, "QueryResult", result, new Vector2(0.74f, 0.03f), new Vector2(0.97f, 0.44f));
    }

    private static void CreateBdMiniTable(Transform parent, string name, string title, string[] headers, string[][] rows, Vector2 min, Vector2 max, Color accent)
    {
        RectTransform table = CreatePanel(parent, name, min, max, BdPanelLight);
        CreatePanel(table, "Accent", new Vector2(0f, 0f), new Vector2(0.018f, 1f), accent);
        TMP_Text tableTitle = CreateText(table, "Title", title, new Vector2(0.04f, 0.79f), new Vector2(0.96f, 0.97f), 30, TextAlignmentOptions.Left);
        tableTitle.fontStyle = FontStyles.Bold;
        int columns = headers.Length;
        float left = 0.035f;
        float right = 0.985f;
        float width = (right - left) / columns;
        for (int column = 0; column < columns; column++)
        {
            RectTransform header = CreatePanel(table, "Header_" + column,
                new Vector2(left + column * width, 0.38f), new Vector2(left + (column + 1) * width - 0.006f, 0.78f),
                new Color(0.07f, 0.22f, 0.30f, 0.98f));
            TMP_Text text = CreateText(header, "Text", headers[column], new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.98f), 30, TextAlignmentOptions.Center);
            text.fontSizeMin = 30f;
            text.fontStyle = FontStyles.Bold;
        }
        float rowHeight = 0.16f;
        for (int row = 0; row < rows.Length; row++)
        {
            float top = 0.37f - row * rowHeight;
            float bottom = top - rowHeight + 0.01f;
            for (int column = 0; column < columns; column++)
            {
                RectTransform cell = CreatePanel(table, $"Row_{row}_Cell_{column}",
                    new Vector2(left + column * width, bottom), new Vector2(left + (column + 1) * width - 0.006f, top),
                    new Color(0.08f, 0.11f, 0.15f, 0.98f));
                TMP_Text text = CreateText(cell, "Text", rows[row][column], new Vector2(0.03f, 0.08f), new Vector2(0.97f, 0.92f), 30, TextAlignmentOptions.Center);
                text.fontSizeMin = 30f;
            }
        }
    }

    private static void BuildBdScatter(RectTransform content, BdScreen definition)
    {
        bool kMeansSteps = definition.stepId == "bigdata_kmeans_steps";
        bool needsWideLegend = kMeansSteps || definition.stepId == "bigdata_task_clustering";
        float plotRight = kMeansSteps ? 0.54f : needsWideLegend ? 0.58f : 0.68f;
        RectTransform chart = CreatePanel(content, "Plot", new Vector2(0.035f, 0.12f), new Vector2(plotRight, 0.92f), new Color(0.025f, 0.038f, 0.058f, 1f));
        CreateLine(chart, "XAxis", new Vector2(0.12f, 0.15f), new Vector2(0.92f, 0.15f), new Color(0.74f, 0.84f, 0.92f, 1f), 4f);
        CreateLine(chart, "YAxis", new Vector2(0.12f, 0.15f), new Vector2(0.12f, 0.90f), new Color(0.74f, 0.84f, 0.92f, 1f), 4f);

        bool regression = definition.stepId.Contains("regression") || definition.stepId.Contains("task_regression");
        bool interpretation = definition.stepId == "bigdata_kmeans_interpretation";
        Vector2[] points;
        Color[] colors;
        if (regression)
        {
            points = new[]
            {
                new Vector2(0.21f, 0.27f), new Vector2(0.29f, 0.34f), new Vector2(0.37f, 0.39f),
                new Vector2(0.46f, 0.48f), new Vector2(0.55f, 0.54f), new Vector2(0.64f, 0.64f),
                new Vector2(0.72f, 0.69f), new Vector2(0.81f, 0.77f), new Vector2(0.87f, 0.80f),
            };
            colors = new[] { BdCyan, BdCyan, BdCyan, BdCyan, BdCyan, BdCyan, BdCyan, BdCyan, BdCyan };
            CreateLine(chart, "FitLine", new Vector2(0.18f, 0.24f), new Vector2(0.88f, 0.82f), BdGreen, 6f);
            AddBdAxisMeaning(chart, "Filling time (milliseconds)", "Packet weight (grams)", "100", "500", "490", "510");
        }
        else
        {
            points = new[]
            {
                new Vector2(0.24f, 0.30f), new Vector2(0.29f, 0.38f), new Vector2(0.34f, 0.27f),
                new Vector2(0.52f, 0.60f), new Vector2(0.58f, 0.70f), new Vector2(0.64f, 0.59f),
                new Vector2(0.78f, 0.70f), new Vector2(0.84f, 0.80f), new Vector2(0.74f, 0.76f),
            };
            colors = interpretation
                ? new[] { BdGreen, BdGreen, BdGreen, BdCyan, BdCyan, BdCyan, BdRed, BdRed, BdRed }
                : new[] { BdCyan, BdCyan, BdCyan, BdGreen, BdGreen, BdGreen, BdOrange, BdOrange, BdOrange };
            AddBdAxisMeaning(chart, "Vibration root mean square (millimetres per second)", "Bearing temperature (degrees Celsius)", "0", "12", "30", "100");
        }
        for (int i = 0; i < points.Length; i++)
        {
            CreateMarker(chart, "Point_" + i, points[i], 15f, colors[i]);
        }
        if (definition.stepId == "bigdata_kmeans_steps")
        {
            CreateMarker(chart, "CentroidA", new Vector2(0.29f, 0.32f), 24f, Color.white);
            CreateMarker(chart, "CentroidB", new Vector2(0.58f, 0.63f), 24f, Color.white);
            CreateMarker(chart, "CentroidC", new Vector2(0.79f, 0.75f), 24f, Color.white);
            TMP_Text centroidLegend = CreateText(chart, "CentroidLegend", "White square = center",
                new Vector2(0.38f, 0.22f), new Vector2(0.92f, 0.31f), 30, TextAlignmentOptions.Right);
            centroidLegend.fontSizeMin = 30f;
            centroidLegend.color = new Color(0.82f, 0.90f, 0.96f, 1f);
        }

        float legendLeft = kMeansSteps ? 0.56f : needsWideLegend ? 0.61f : 0.71f;
        RectTransform legend = CreatePanel(content, "Legend", new Vector2(legendLeft, 0.12f), new Vector2(0.97f, 0.92f), BdPanel);
        int count = definition.items == null ? 0 : definition.items.Length;
        if (kMeansSteps && count == 4)
        {
            BuildBdKMeansStepGrid(legend, definition.items);
            return;
        }
        float height = 0.82f / Mathf.Max(1, count);
        for (int i = 0; i < count; i++)
        {
            float top = 0.93f - i * height;
            CreateBdCard(legend, "Legend_" + i, definition.items[i], new Vector2(0.04f, top - height + 0.025f), new Vector2(0.96f, top),
                32, 30, 30f, 30f, 0.65f, 0.63f);
        }
    }

    private static void BuildBdKMeansStepGrid(RectTransform legend, BdItem[] items)
    {
        Vector2[] mins =
        {
            new Vector2(0.025f, 0.53f), new Vector2(0.525f, 0.53f),
            new Vector2(0.525f, 0.03f), new Vector2(0.025f, 0.03f),
        };
        Vector2[] maxs =
        {
            new Vector2(0.475f, 0.97f), new Vector2(0.975f, 0.97f),
            new Vector2(0.975f, 0.47f), new Vector2(0.475f, 0.47f),
        };

        CreateLine(legend, "StepOneToTwo", new Vector2(0.475f, 0.75f), new Vector2(0.525f, 0.75f), BdCyan, 5f);
        CreateBdArrowHead(legend, "StepOneToTwoHead", new Vector2(0.475f, 0.75f), new Vector2(0.525f, 0.75f), BdCyan, 18f);
        CreateLine(legend, "StepTwoToThree", new Vector2(0.75f, 0.53f), new Vector2(0.75f, 0.47f), BdCyan, 5f);
        CreateBdArrowHead(legend, "StepTwoToThreeHead", new Vector2(0.75f, 0.53f), new Vector2(0.75f, 0.47f), BdCyan, 18f);
        CreateLine(legend, "StepThreeToFour", new Vector2(0.525f, 0.25f), new Vector2(0.475f, 0.25f), BdCyan, 5f);
        CreateBdArrowHead(legend, "StepThreeToFourHead", new Vector2(0.525f, 0.25f), new Vector2(0.475f, 0.25f), BdCyan, 18f);

        CreateLine(legend, "RepeatDown", new Vector2(0.025f, 0.25f), new Vector2(0.005f, 0.25f), BdYellow, 4f);
        CreateLine(legend, "RepeatUp", new Vector2(0.005f, 0.25f), new Vector2(0.005f, 0.75f), BdYellow, 4f);
        CreateLine(legend, "RepeatIn", new Vector2(0.005f, 0.75f), new Vector2(0.025f, 0.75f), BdYellow, 4f);
        CreateBdArrowHead(legend, "RepeatHead", new Vector2(0.005f, 0.75f), new Vector2(0.025f, 0.75f), BdYellow, 18f);

        for (int i = 0; i < items.Length; i++)
        {
            CreateBdCard(legend, "Legend_" + i, items[i], mins[i], maxs[i],
                30, 30, 30f, 30f, 0.72f, 0.70f);
        }
    }

    private static void AddBdAxisMeaning(RectTransform chart, string xLabel, string yLabel, string xMin, string xMax, string yMin, string yMax)
    {
        Color labelColor = new Color(0.72f, 0.88f, 0.96f, 1f);
        TMP_Text xTitle = CreateText(chart, "XAxisMeaning", "Horizontal: " + xLabel, new Vector2(0.18f, 0.002f), new Vector2(0.90f, 0.135f), 19, TextAlignmentOptions.Center);
        xTitle.fontSizeMin = 14f;
        xTitle.color = labelColor;
        TMP_Text yTitle = CreateText(chart, "YAxisMeaning", "Vertical: " + yLabel, new Vector2(0.12f, 0.84f), new Vector2(0.90f, 0.995f), 19, TextAlignmentOptions.Left);
        yTitle.fontSizeMin = 14f;
        yTitle.color = labelColor;

        CreateText(chart, "XMin", xMin, new Vector2(0.065f, 0.055f), new Vector2(0.21f, 0.15f), 16, TextAlignmentOptions.Center);
        CreateText(chart, "XMax", xMax, new Vector2(0.84f, 0.055f), new Vector2(0.985f, 0.15f), 16, TextAlignmentOptions.Center);
        CreateText(chart, "YMin", yMin, new Vector2(0.005f, 0.10f), new Vector2(0.11f, 0.21f), 16, TextAlignmentOptions.Right);
        CreateText(chart, "YMax", yMax, new Vector2(0.005f, 0.83f), new Vector2(0.11f, 0.95f), 16, TextAlignmentOptions.Right);
    }

    private static void BuildBdChart(RectTransform content, BdScreen definition)
    {
        bool needsWideNotes = definition.stepId == "bigdata_kmeans_elbow"
            || definition.stepId == "bigdata_regression_linear"
            || definition.stepId == "bigdata_classification_logistic";
        RectTransform chart = CreatePanel(content, "Chart", new Vector2(0.04f, 0.12f), new Vector2(needsWideNotes ? 0.64f : 0.70f, 0.92f), new Color(0.025f, 0.038f, 0.058f, 1f));
        Color axis = new Color(0.74f, 0.84f, 0.92f, 1f);
        CreateLine(chart, "XAxis", new Vector2(0.12f, 0.14f), new Vector2(0.92f, 0.14f), axis, 4f);
        CreateLine(chart, "YAxis", new Vector2(0.12f, 0.14f), new Vector2(0.12f, 0.90f), axis, 4f);

        if (definition.stepId.Contains("elbow"))
        {
            Vector2[] curve = { new Vector2(0.18f, 0.82f), new Vector2(0.28f, 0.59f), new Vector2(0.39f, 0.40f), new Vector2(0.50f, 0.31f), new Vector2(0.62f, 0.26f), new Vector2(0.76f, 0.23f), new Vector2(0.88f, 0.21f) };
            CreateBdPolyline(chart, "ElbowCurve", curve, BdOrange, 6f);
            CreateMarker(chart, "Elbow", curve[2], 24f, BdRed);
            CreateText(chart, "ElbowLabel", "elbow: K = 3", new Vector2(0.30f, 0.39f), new Vector2(0.52f, 0.51f), 23, TextAlignmentOptions.Center);
            AddBdAxisMeaning(chart, "Number of clusters", "Within-cluster sum of squares (unitless)", "1", "8", "0", "high");
        }
        else if (definition.stepId.Contains("overfitting"))
        {
            CreateBdPolyline(chart, "TrainCurve", new[] { new Vector2(0.17f, 0.30f), new Vector2(0.34f, 0.48f), new Vector2(0.54f, 0.68f), new Vector2(0.88f, 0.82f) }, BdGreen, 6f);
            CreateBdPolyline(chart, "TestCurve", new[] { new Vector2(0.17f, 0.28f), new Vector2(0.34f, 0.47f), new Vector2(0.54f, 0.55f), new Vector2(0.70f, 0.49f), new Vector2(0.88f, 0.37f) }, BdRed, 6f);
            CreateText(chart, "Legend", "green: training     red: unseen test", new Vector2(0.25f, 0.80f), new Vector2(0.90f, 0.91f), 23, TextAlignmentOptions.Right);
            AddBdAxisMeaning(chart, "Model complexity (unitless)", "Evaluation score (0..1)", "low", "high", "0", "1");
        }
        else if (definition.stepId.Contains("imbalance"))
        {
            CreatePanel(chart, "NormalBar", new Vector2(0.22f, 0.14f), new Vector2(0.48f, 0.82f), new Color(BdGreen.r, BdGreen.g, BdGreen.b, 0.86f));
            CreatePanel(chart, "FailureBar", new Vector2(0.62f, 0.14f), new Vector2(0.82f, 0.20f), new Color(BdRed.r, BdRed.g, BdRed.b, 0.94f));
            CreateText(chart, "NormalLabel", "99 Normal\npredicted Normal", new Vector2(0.18f, 0.54f), new Vector2(0.52f, 0.78f), 27, TextAlignmentOptions.Center);
            CreateText(chart, "FailureLabel", "1 Failure\nmissed", new Vector2(0.58f, 0.22f), new Vector2(0.86f, 0.40f), 27, TextAlignmentOptions.Center);
            AddBdAxisMeaning(chart, "Actual class (category)", "Record count (records)", "", "", "0", "100");
            CreateText(chart, "NormalCategory", "Normal", new Vector2(0.22f, 0.045f), new Vector2(0.48f, 0.14f), 17, TextAlignmentOptions.Center);
            CreateText(chart, "FailureCategory", "Failure", new Vector2(0.59f, 0.045f), new Vector2(0.85f, 0.14f), 17, TextAlignmentOptions.Center);
        }
        else if (definition.stepId.Contains("logistic"))
        {
            Vector2[] sigmoid = { new Vector2(0.18f, 0.20f), new Vector2(0.30f, 0.23f), new Vector2(0.42f, 0.32f), new Vector2(0.52f, 0.52f), new Vector2(0.62f, 0.72f), new Vector2(0.76f, 0.82f), new Vector2(0.88f, 0.85f) };
            CreateBdPolyline(chart, "Sigmoid", sigmoid, BdCyan, 7f);
            CreateLine(chart, "Threshold", new Vector2(0.12f, 0.52f), new Vector2(0.92f, 0.52f), BdOrange, 4f);
            CreateText(chart, "ThresholdLabel", "threshold = 0.50", new Vector2(0.58f, 0.53f), new Vector2(0.90f, 0.64f), 24, TextAlignmentOptions.Center);
            CreateLine(chart, "InputGuide", new Vector2(0.76f, 0.14f), new Vector2(0.76f, 0.82f), new Color(BdPurple.r, BdPurple.g, BdPurple.b, 0.65f), 3f);
            CreateMarker(chart, "ProbabilityPoint", new Vector2(0.76f, 0.82f), 18f, BdRed);
            AddBdAxisMeaning(chart, "Vibration root mean square (millimetres per second)", "Failure probability (0 to 1; unitless)", "0", "12", "0", "1");
        }
        else
        {
            Vector2[] points = { new Vector2(0.20f, 0.25f), new Vector2(0.31f, 0.34f), new Vector2(0.44f, 0.42f), new Vector2(0.56f, 0.57f), new Vector2(0.70f, 0.66f), new Vector2(0.85f, 0.79f) };
            for (int i = 0; i < points.Length; i++) CreateMarker(chart, "Point_" + i, points[i], 16f, BdCyan);
            CreateLine(chart, "Fit", new Vector2(0.18f, 0.22f), new Vector2(0.88f, 0.82f), BdGreen, 6f);
            AddBdAxisMeaning(chart, "Motor speed (revolutions per minute)", "Energy use (kilowatt-hours per shift)", "0", "3000", "0", "120");
        }

        RectTransform legend = CreatePanel(content, "Notes", new Vector2(needsWideNotes ? 0.67f : 0.73f, 0.12f), new Vector2(0.96f, 0.92f), BdPanel);
        if (definition.stepId == "bigdata_kmeans_elbow")
        {
            BdItem summary = Bdi("Read the curve",
                "Clusters tested: 1 to 8\nError: squared distance to centers\nBend: after 3, gains become small",
                BdOrange);
            CreateBdCard(legend, "ElbowSummary", summary, new Vector2(0.06f, 0.12f), new Vector2(0.94f, 0.88f),
                32, 30, 30f, 30f, 0.72f, 0.68f);
            return;
        }
        if (definition.stepId == "bigdata_regression_linear")
        {
            CreateBdCard(legend, "LinearSummary_0", definition.items[0], new Vector2(0.05f, 0.69f), new Vector2(0.95f, 0.95f),
                30, 30, 30f, 30f, 0.62f, 0.60f);
            CreateBdCard(legend, "LinearSummary_1", definition.items[1], new Vector2(0.05f, 0.37f), new Vector2(0.95f, 0.63f),
                30, 30, 30f, 30f, 0.62f, 0.60f);
            CreateBdCard(legend, "LinearSummary_2", definition.items[2], new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.31f),
                30, 30, 30f, 30f, 0.62f, 0.60f);
            return;
        }
        if (definition.stepId == "bigdata_classification_logistic")
        {
            BdItem summary = Bdi("Worked example", "Vibration: 8.5\nUnit: millimetres per second\nFailure probability: 0.82\n0.82 exceeds 0.50 -> Failure", BdRed);
            CreateBdCard(legend, "LogisticSummary", summary, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f),
                32, 30, 30f, 30f, 0.75f, 0.73f);
            return;
        }
        int count = definition.items == null ? 0 : definition.items.Length;
        float height = 0.82f / Mathf.Max(1, count);
        for (int i = 0; i < count; i++)
        {
            float top = 0.93f - i * height;
            CreateBdCard(legend, "Note_" + i, definition.items[i], new Vector2(0.04f, top - height + 0.025f), new Vector2(0.96f, top),
                32, 30, 30f, 30f, 0.53f, 0.52f);
        }
    }

    private static void CreateBdPolyline(Transform parent, string name, Vector2[] points, Color color, float thickness)
    {
        if (points == null) return;
        for (int i = 0; i + 1 < points.Length; i++)
        {
            CreateLine(parent, name + "_" + i, points[i], points[i + 1], color, thickness);
        }
    }

    private static void BuildBdMatrix(RectTransform content, BdScreen definition)
    {
        if (definition.stepId == "bigdata_task_classification")
        {
            BuildBdClassificationFlow(content, definition);
            return;
        }
        if (definition.stepId == "bigdata_classification_metrics")
        {
            BuildBdConfusionMatrix(content, definition);
            return;
        }

        int count = definition.items == null ? 0 : definition.items.Length;
        int columns = 2;
        int rows = Mathf.CeilToInt(count / 2f);
        float gap = 0.025f;
        float width = (1f - gap * 3f) / 2f;
        float height = (1f - gap * (rows + 1)) / Mathf.Max(1, rows);
        for (int i = 0; i < count; i++)
        {
            int row = i / columns;
            int col = i % columns;
            float left = gap + col * (width + gap);
            float top = 1f - gap - row * (height + gap);
            CreateBdCard(content, "Matrix_" + i, definition.items[i], new Vector2(left, top - height), new Vector2(left + width, top));
        }
    }

    private static void BuildBdClassificationFlow(RectTransform content, BdScreen definition)
    {
        RectTransform modelCard = CreatePanel(content, "Classifier", new Vector2(0.40f, 0.31f), new Vector2(0.64f, 0.70f), BdPanelLight);
        CreatePanel(modelCard, "Accent", new Vector2(0f, 0f), new Vector2(0.025f, 1f), BdPurple);
        TMP_Text modelTitle = CreateText(modelCard, "Title", "Trained classifier", new Vector2(0.08f, 0.58f), new Vector2(0.94f, 0.91f), 30, TextAlignmentOptions.Left);
        modelTitle.fontSizeMin = 23f;
        modelTitle.fontStyle = FontStyles.Bold;
        TMP_Text modelDetail = CreateText(modelCard, "Detail", "learns a boundary from features and known labels", new Vector2(0.08f, 0.11f), new Vector2(0.94f, 0.56f), 24, TextAlignmentOptions.Left);
        modelDetail.fontSizeMin = 18f;

        CreateLine(content, "FeaturesToModel", new Vector2(0.36f, 0.70f), new Vector2(0.40f, 0.58f), BdCyan, 6f);
        CreateBdArrowHead(content, "FeaturesToModelHead", new Vector2(0.36f, 0.70f), new Vector2(0.40f, 0.58f), BdCyan, 24f);
        CreateLine(content, "LabelsToModel", new Vector2(0.36f, 0.29f), new Vector2(0.40f, 0.43f), BdOrange, 6f);
        CreateBdArrowHead(content, "LabelsToModelHead", new Vector2(0.36f, 0.29f), new Vector2(0.40f, 0.43f), BdOrange, 24f);
        CreateLine(content, "ModelToOutput", new Vector2(0.64f, 0.50f), new Vector2(0.68f, 0.50f), BdGreen, 6f);
        CreateBdArrowHead(content, "ModelToOutputHead", new Vector2(0.64f, 0.50f), new Vector2(0.68f, 0.50f), BdGreen, 24f);

        CreateBdCard(content, "FeatureInput", definition.items[0], new Vector2(0.035f, 0.48f), new Vector2(0.36f, 0.96f),
            32, 30, 30f, 30f, 0.76f, 0.74f);
        CreateBdCard(content, "KnownLabels", definition.items[1], new Vector2(0.035f, 0.07f), new Vector2(0.36f, 0.45f),
            32, 30, 30f, 30f, 0.70f, 0.68f);
        CreateBdCard(content, "PredictedOutput", definition.items[3], new Vector2(0.68f, 0.25f), new Vector2(0.975f, 0.77f),
            32, 30, 30f, 30f, 0.74f, 0.72f);

        TMP_Text trainingMeaning = CreateText(content, "TrainingMeaning", "TRAINING\nfeatures + known labels -> learn classifier",
            new Vector2(0.31f, 0.09f), new Vector2(0.65f, 0.25f), 20, TextAlignmentOptions.Center);
        trainingMeaning.fontSizeMin = 15f;
        trainingMeaning.color = new Color(0.72f, 0.90f, 0.98f, 1f);
        TMP_Text inferenceMeaning = CreateText(content, "InferenceMeaning", "INFERENCE\nnew features -> predicted known label",
            new Vector2(0.67f, 0.09f), new Vector2(0.96f, 0.25f), 20, TextAlignmentOptions.Center);
        inferenceMeaning.fontSizeMin = 15f;
        inferenceMeaning.color = new Color(0.72f, 0.90f, 0.98f, 1f);
    }

    private static void BuildBdConfusionMatrix(RectTransform content, BdScreen definition)
    {
        TMP_Text columnAxis = CreateText(content, "ActualAxis", "ACTUAL CLASS", new Vector2(0.20f, 0.92f), new Vector2(0.565f, 0.99f), 30, TextAlignmentOptions.Center);
        columnAxis.fontSizeMin = 30f;
        columnAxis.fontStyle = FontStyles.Bold;
        columnAxis.color = new Color(0.72f, 0.90f, 0.98f, 1f);
        CreateText(content, "ActualFailure", "Failure", new Vector2(0.20f, 0.84f), new Vector2(0.375f, 0.92f), 30, TextAlignmentOptions.Center);
        CreateText(content, "ActualNormal", "Normal", new Vector2(0.39f, 0.84f), new Vector2(0.565f, 0.92f), 30, TextAlignmentOptions.Center);

        TMP_Text rowAxis = CreateText(content, "PredictedAxis", "PREDICTED\nCLASS", new Vector2(0.005f, 0.43f), new Vector2(0.18f, 0.58f), 30, TextAlignmentOptions.Center);
        rowAxis.fontSizeMin = 30f;
        rowAxis.fontStyle = FontStyles.Bold;
        rowAxis.color = new Color(0.72f, 0.90f, 0.98f, 1f);
        CreateText(content, "PredictedFailure", "Failure", new Vector2(0.02f, 0.65f), new Vector2(0.18f, 0.77f), 30, TextAlignmentOptions.Center);
        CreateText(content, "PredictedNormal", "Normal", new Vector2(0.02f, 0.22f), new Vector2(0.18f, 0.34f), 30, TextAlignmentOptions.Center);

        Vector2[] cellMins =
        {
            new Vector2(0.20f, 0.50f), new Vector2(0.39f, 0.50f),
            new Vector2(0.20f, 0.10f), new Vector2(0.39f, 0.10f),
        };
        Vector2[] cellMaxs =
        {
            new Vector2(0.375f, 0.82f), new Vector2(0.565f, 0.82f),
            new Vector2(0.375f, 0.42f), new Vector2(0.565f, 0.42f),
        };
        string[] cellTexts =
        {
            "<b>TP = 40</b>\nTrue positive\nFailure detected",
            "<b>FP = 10</b>\nFalse positive\nFalse alert",
            "<b>FN = 40</b>\nFalse negative\nFailure missed",
            "<b>TN = 910</b>\nTrue negative\nNormal unflagged",
        };
        for (int i = 0; i < 4; i++)
        {
            RectTransform cell = CreatePanel(content, "OutcomeCell_" + i, cellMins[i], cellMaxs[i], BdPanelLight);
            CreatePanel(cell, "Accent", new Vector2(0f, 0f), new Vector2(0.025f, 1f), definition.items[i].accent);
            TMP_Text cellText = CreateText(cell, "Text", cellTexts[i], new Vector2(0.08f, 0.07f), new Vector2(0.95f, 0.93f), 30, TextAlignmentOptions.Left);
            cellText.fontSizeMin = 30f;
            cellText.color = new Color(0.84f, 0.93f, 0.98f, 1f);
        }

        RectTransform precision = CreatePanel(content, "PrecisionFormula", new Vector2(0.60f, 0.70f), new Vector2(0.98f, 0.97f), BdPanelLight);
        CreatePanel(precision, "Accent", new Vector2(0f, 0f), new Vector2(0.018f, 1f), BdOrange);
        TMP_Text precisionText = CreateText(precision, "Text",
            "<b>PRECISION — ALERT VIEW</b>\nP = TP / (TP + FP)\n40 / (40 + 10) = 0.80\n80% of alerts were correct.",
            new Vector2(0.05f, 0.05f), new Vector2(0.97f, 0.95f), 30, TextAlignmentOptions.Left);
        precisionText.fontSizeMin = 30f;

        RectTransform recall = CreatePanel(content, "RecallFormula", new Vector2(0.60f, 0.43f), new Vector2(0.98f, 0.68f), BdPanelLight);
        CreatePanel(recall, "Accent", new Vector2(0f, 0f), new Vector2(0.018f, 1f), BdRed);
        TMP_Text recallText = CreateText(recall, "Text",
            "<b>RECALL — FAILURE VIEW</b>\nR = TP / (TP + FN)\n40 / (40 + 40) = 0.50\n50% of failures were detected.",
            new Vector2(0.05f, 0.05f), new Vector2(0.97f, 0.95f), 30, TextAlignmentOptions.Left);
        recallText.fontSizeMin = 30f;

        RectTransform f1 = CreatePanel(content, "F1Formula", new Vector2(0.60f, 0.03f), new Vector2(0.98f, 0.41f), new Color(0.10f, 0.075f, 0.16f, 0.98f));
        CreatePanel(f1, "Accent", new Vector2(0f, 0f), new Vector2(0.018f, 1f), BdPurple);
        TMP_Text f1Text = CreateText(f1, "Text",
            "<b>F1 — HARMONIC MEAN</b>\nF1 = 2 × P × R / (P + R)\nF1 = 2TP / (2TP + FP + FN)\n2 × 0.80 × 0.50 / 1.30 = 0.62\nRange: 0 to 1; both must be high.",
            new Vector2(0.05f, 0.04f), new Vector2(0.97f, 0.96f), 30, TextAlignmentOptions.Left);
        f1Text.fontSizeMin = 30f;
    }

    private static void BuildBdTreeEnsemble(RectTransform content, BdScreen definition)
    {
        int count = definition.items == null ? 0 : definition.items.Length;
        if (count != 4)
        {
            BuildBdCards(content, definition);
            return;
        }

        float[] centers = { 0.13f, 0.37f, 0.61f };
        const float treeHalfWidth = 0.105f;

        RectTransform input = CreatePanel(content, "SameInputRecord", new Vector2(0.20f, 0.82f), new Vector2(0.68f, 0.97f), new Color(0.07f, 0.18f, 0.25f, 0.98f));
        CreatePanel(input, "Accent", new Vector2(0f, 0f), new Vector2(0.018f, 1f), BdBlue);
        TMP_Text inputTitle = CreateText(input, "Title", "ONE NEW RECORD -> ALL TREES", new Vector2(0.04f, 0.50f), new Vector2(0.96f, 0.92f), 23, TextAlignmentOptions.Center);
        inputTitle.fontStyle = FontStyles.Bold;
        TMP_Text inputDetail = CreateText(input, "Detail", "features: speed, temperature, pressure", new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.49f), 30, TextAlignmentOptions.Center);
        inputDetail.fontSizeMin = 16f;

        for (int i = 0; i < 3; i++)
        {
            RectTransform card = CreatePanel(content, "TreeCard_" + i,
                new Vector2(centers[i] - treeHalfWidth, 0.36f), new Vector2(centers[i] + treeHalfWidth, 0.78f), BdPanelLight);
            CreatePanel(card, "Accent", new Vector2(0f, 0f), new Vector2(0.025f, 1f), definition.items[i].accent);
            TMP_Text title = CreateText(card, "Title", definition.items[i].title, new Vector2(0.08f, 0.78f), new Vector2(0.94f, 0.94f), 30, TextAlignmentOptions.Left);
            title.fontSizeMin = 30f;
            title.fontStyle = FontStyles.Bold;
            TMP_Text detail = CreateText(card, "Detail", definition.items[i].detail, new Vector2(0.08f, 0.37f), new Vector2(0.94f, 0.77f), 30, TextAlignmentOptions.Left);
            detail.fontSizeMin = 30f;
            detail.color = new Color(0.80f, 0.90f, 0.96f, 1f);
            CreateMarker(card, "TreeRoot", new Vector2(0.50f, 0.31f), 14f, definition.items[i].accent);
            CreateLine(card, "BranchL", new Vector2(0.50f, 0.31f), new Vector2(0.30f, 0.14f), definition.items[i].accent, 4f);
            CreateLine(card, "BranchR", new Vector2(0.50f, 0.31f), new Vector2(0.70f, 0.14f), definition.items[i].accent, 4f);
            CreateMarker(card, "LeafL", new Vector2(0.30f, 0.14f), 11f, BdCyan);
            CreateMarker(card, "LeafR", new Vector2(0.70f, 0.14f), 11f, BdGreen);
        }

        RectTransform equation = CreatePanel(content, "AverageEquation", new Vector2(0.25f, 0.04f), new Vector2(0.71f, 0.29f), new Color(0.08f, 0.14f, 0.19f, 0.98f));
        TMP_Text equationText = CreateText(equation, "Text", "TREE PREDICTIONS IN GRAMS\n(498 + 505 + 502) / 3 = 501.7 grams",
            new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), 30, TextAlignmentOptions.Center);
        equationText.fontSizeMin = 30f;
        equationText.color = Color.white;

        CreateBdCard(content, "AggregateCard", definition.items[3], new Vector2(0.77f, 0.36f), new Vector2(0.985f, 0.78f),
            32, 30, 30f, 30f, 0.70f, 0.68f);
        TMP_Text explanation = CreateText(content, "AggregationMeaning", "Numeric predictions -> arithmetic mean",
            new Vector2(0.73f, 0.10f), new Vector2(0.99f, 0.29f), 30, TextAlignmentOptions.Center);
        explanation.fontSizeMin = 30f;
        explanation.color = new Color(0.78f, 0.90f, 0.96f, 1f);

        // Draw external connectors after every opaque card so the lines and arrowheads
        // stay visible. End each connector at a card border instead of underneath it.
        for (int i = 0; i < 3; i++)
        {
            Vector2 branchStart = new Vector2(0.44f, 0.82f);
            Vector2 branchEnd = new Vector2(centers[i], 0.78f);
            CreateLine(content, "InputToTree_" + i, branchStart, branchEnd, definition.items[i].accent, 5f);
            CreateBdArrowHead(content, "InputToTreeArrow_" + i, branchStart, branchEnd, definition.items[i].accent, 22f);

            Vector2 outputStart = new Vector2(centers[i], 0.36f);
            Vector2 outputEnd = new Vector2(0.36f + i * 0.12f, 0.29f);
            CreateLine(content, "TreeToAverage_" + i, outputStart, outputEnd, definition.items[i].accent, 5f);
            CreateBdArrowHead(content, "TreeToAverageArrow_" + i, outputStart, outputEnd, definition.items[i].accent, 22f);
        }

        Vector2 averageStart = new Vector2(0.71f, 0.27f);
        Vector2 finalEnd = new Vector2(0.77f, 0.38f);
        CreateLine(content, "AverageToFinal", averageStart, finalEnd, BdPurple, 7f);
        CreateBdArrowHead(content, "AverageToFinalHead", averageStart, finalEnd, BdPurple, 24f);
    }

    private static void BuildBdRequirement(RectTransform content, BdScreen definition)
    {
        int count = definition.items == null ? 0 : definition.items.Length;
        float gap = 0.018f;
        float width = (1f - gap * (count + 1)) / Mathf.Max(1, count);
        for (int i = 0; i < count; i++)
        {
            float left = gap + i * (width + gap);
            CreateBdCard(content, "RequirementField_" + i, definition.items[i], new Vector2(left, 0.35f), new Vector2(left + width, 0.88f));
        }
        RectTransform statement = CreatePanel(content, "RequirementStatement", new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.28f), new Color(0.05f, 0.20f, 0.16f, 0.96f));
        TMP_Text text = CreateText(statement, "Text", "Predict the defined failure at least 24 hours ahead with recall of at least 90% and false-positive rate of at most 5% on time-separated held-out data; then issue the defined maintenance alert.", new Vector2(0.03f, 0.08f), new Vector2(0.97f, 0.92f), 28, TextAlignmentOptions.Center);
        text.fontSizeMin = 21f;
    }
}
#endif
