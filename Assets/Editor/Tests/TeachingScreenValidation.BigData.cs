using System.Collections.Generic;
using System.Linq;
using System.Text;
using System;
using TMPro;
using UnityEditor;
using UnityEngine.UI;
using UnityEngine;

public static partial class TeachingScreenValidation
{
    private const string Level5BigDataFolder = RootPrefabFolder + "/level5/bigdata";
    private const int ExpectedBigDataScreenCount = 37;
    private const float BigDataMinimumFontSize = 30f;

    private static readonly string[] BigDataConceptImageStepIds =
    {
        "bigdata_regression_metrics",
    };

    private static readonly Color BdCyan = new Color(0.10f, 0.70f, 0.86f, 1f);
    private static readonly Color BdBlue = new Color(0.20f, 0.43f, 0.78f, 1f);
    private static readonly Color BdGreen = new Color(0.18f, 0.68f, 0.43f, 1f);
    private static readonly Color BdOrange = new Color(0.92f, 0.52f, 0.15f, 1f);
    private static readonly Color BdPurple = new Color(0.50f, 0.37f, 0.78f, 1f);
    private static readonly Color BdRed = new Color(0.84f, 0.28f, 0.28f, 1f);
    private static readonly Color BdYellow = new Color(0.95f, 0.76f, 0.18f, 1f);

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

    private static string GetBigDataPrefabPath(BdScreen definition)
    {
        return $"{Level5BigDataFolder}/{definition.folder}/{definition.stepId}.prefab";
    }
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
    private static void ValidateBigDataDialogueHighlights(
        BdScreen definition,
        GameObject prefab,
        List<string> issues,
        HashSet<string> globalLineIds,
        ref int totalLineCount,
        ref int playerLineCount)
    {
        IReadOnlyList<DialogueHighlightYarnLine> lines = DialogueHighlightYarnIndex.GetLines(definition.stepId);
        totalLineCount += lines.Count;
        HashSet<string> currentLineIds = new HashSet<string>(StringComparer.Ordinal);
        HashSet<string> playerLineIds = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < lines.Count; i++)
        {
            DialogueHighlightYarnLine line = lines[i];
            string normalizedLineId = NormalizeBigDataHighlightLineId(line.LineId);
            if (string.IsNullOrWhiteSpace(normalizedLineId))
            {
                issues.Add(definition.stepId + $": dialogue line {i} has no stable #line ID");
                continue;
            }

            currentLineIds.Add(normalizedLineId);
            if (!globalLineIds.Add(normalizedLineId))
            {
                issues.Add(definition.stepId + ": duplicate dialogue line ID " + normalizedLineId);
            }
            if (string.Equals(line.Speaker, "You", StringComparison.OrdinalIgnoreCase))
            {
                playerLineCount++;
                playerLineIds.Add(normalizedLineId);
            }
        }

        DialogueHighlightAuthoring authoring = prefab.GetComponent<DialogueHighlightAuthoring>();
        if (authoring == null)
        {
            issues.Add(definition.stepId + ": missing DialogueHighlightAuthoring");
            return;
        }

        DialogueHighlightRegion[] regions = prefab.GetComponentsInChildren<DialogueHighlightRegion>(true);
        Dictionary<string, DialogueHighlightRegion> regionsById = new Dictionary<string, DialogueHighlightRegion>(StringComparer.Ordinal);
        for (int i = 0; i < regions.Length; i++)
        {
            DialogueHighlightRegion region = regions[i];
            if (region == null || string.IsNullOrWhiteSpace(region.RegionId))
            {
                issues.Add(definition.stepId + ": contains a highlight region without a region ID");
                continue;
            }
            if (!regionsById.TryAdd(region.RegionId, region))
            {
                issues.Add(definition.stepId + ": duplicate highlight region ID " + region.RegionId);
            }

            RectTransform rect = region.RectTransform;
            if (rect == null || rect.rect.width <= 0.5f || rect.rect.height <= 0.5f)
            {
                issues.Add(definition.stepId + ": highlight region has no visible area " + region.RegionId);
            }
        }

        Dictionary<string, HashSet<string>> boundRegionIdsByLine = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        for (int bindingIndex = 0; bindingIndex < authoring.Bindings.Count; bindingIndex++)
        {
            DialogueHighlightBinding binding = authoring.Bindings[bindingIndex];
            if (binding == null)
            {
                issues.Add(definition.stepId + ": contains a null dialogue-highlight binding");
                continue;
            }

            string normalizedLineId = NormalizeBigDataHighlightLineId(binding.LineId);
            if (!currentLineIds.Contains(normalizedLineId))
            {
                issues.Add(definition.stepId + ": binding references stale line ID " + binding.LineId);
            }
            if (playerLineIds.Contains(normalizedLineId))
            {
                issues.Add(definition.stepId + ": player dialogue must not highlight content (" + binding.LineId + ")");
            }

            if (!boundRegionIdsByLine.TryGetValue(normalizedLineId, out HashSet<string> boundRegionIds))
            {
                boundRegionIds = new HashSet<string>(StringComparer.Ordinal);
                boundRegionIdsByLine.Add(normalizedLineId, boundRegionIds);
            }
            for (int regionIndex = 0; regionIndex < binding.Regions.Count; regionIndex++)
            {
                DialogueHighlightRegion region = binding.Regions[regionIndex];
                if (region == null)
                {
                    issues.Add(definition.stepId + ": binding " + binding.LineId + " contains a missing region reference");
                    continue;
                }
                boundRegionIds.Add(region.RegionId);
            }
        }

        BdHighlightPageSpec pageSpec = BuildBigDataHighlightPageSpecs()
            .FirstOrDefault(spec => string.Equals(spec.stepId, definition.stepId, StringComparison.Ordinal));
        if (pageSpec == null)
        {
            issues.Add(definition.stepId + ": missing expected highlight specification");
            return;
        }

        for (int regionIndex = 0; regionIndex < pageSpec.regions.Length; regionIndex++)
        {
            if (!regionsById.ContainsKey(pageSpec.regions[regionIndex].id))
            {
                issues.Add(definition.stepId + ": missing expected highlight region " + pageSpec.regions[regionIndex].id);
            }
        }

        for (int bindingIndex = 0; bindingIndex < pageSpec.bindings.Length; bindingIndex++)
        {
            BdHighlightBindingSpec expectedBinding = pageSpec.bindings[bindingIndex];
            if (expectedBinding.lineIndex < 0 || expectedBinding.lineIndex >= lines.Count)
            {
                issues.Add(definition.stepId + $": expected binding line index {expectedBinding.lineIndex} is out of range");
                continue;
            }

            DialogueHighlightYarnLine expectedLine = lines[expectedBinding.lineIndex];
            if (!string.Equals(expectedLine.Speaker, "Chris", StringComparison.OrdinalIgnoreCase))
            {
                issues.Add(definition.stepId + $": expected binding line {expectedBinding.lineIndex} is not Chris dialogue");
                continue;
            }

            string normalizedLineId = NormalizeBigDataHighlightLineId(expectedLine.LineId);
            if (!boundRegionIdsByLine.TryGetValue(normalizedLineId, out HashSet<string> actualRegionIds))
            {
                issues.Add(definition.stepId + $": dialogue line {expectedBinding.lineIndex} has no highlight binding");
                continue;
            }

            for (int regionIndex = 0; regionIndex < expectedBinding.regionIds.Length; regionIndex++)
            {
                string expectedRegionId = expectedBinding.regionIds[regionIndex];
                if (!actualRegionIds.Contains(expectedRegionId))
                {
                    issues.Add(definition.stepId + $": dialogue line {expectedBinding.lineIndex} is not bound to {expectedRegionId}");
                }
            }
        }
    }

    private static string NormalizeBigDataHighlightLineId(string lineId)
    {
        if (string.IsNullOrWhiteSpace(lineId))
        {
            return string.Empty;
        }
        string trimmed = lineId.Trim();
        return trimmed.StartsWith("line:", StringComparison.Ordinal)
            ? trimmed
            : "line:" + trimmed;
    }
    private const int ExpectedBigDataDialogueLineCount = 170;
    private const int ExpectedBigDataPlayerLineCount = 34;

    private sealed class BdHighlightRegionSpec
    {
        public string id;
        public string label;
        public string[] selectors;
        public bool useNormalizedRect;
        public Vector2 normalizedMin;
        public Vector2 normalizedMax;
        public float padding = 10f;
    }

    private sealed class BdHighlightBindingSpec
    {
        public int lineIndex;
        public string[] regionIds;
    }

    private sealed class BdHighlightPageSpec
    {
        public string stepId;
        public BdHighlightRegionSpec[] regions;
        public BdHighlightBindingSpec[] bindings;
    }

    private static BdHighlightRegionSpec BdR(string id, string label, params string[] selectors)
    {
        return new BdHighlightRegionSpec
        {
            id = id,
            label = label,
            selectors = selectors,
            normalizedMin = Vector2.zero,
            normalizedMax = Vector2.one
        };
    }

    private static BdHighlightRegionSpec BdRS(
        string id,
        string label,
        string selector,
        Vector2 normalizedMin,
        Vector2 normalizedMax)
    {
        return new BdHighlightRegionSpec
        {
            id = id,
            label = label,
            selectors = new[] { selector },
            useNormalizedRect = true,
            normalizedMin = normalizedMin,
            normalizedMax = normalizedMax,
            padding = 5f
        };
    }

    private static BdHighlightBindingSpec BdB(int lineIndex, params string[] regionIds)
    {
        return new BdHighlightBindingSpec { lineIndex = lineIndex, regionIds = regionIds };
    }

    private static BdHighlightPageSpec BdP(
        string stepId,
        BdHighlightRegionSpec[] regions,
        BdHighlightBindingSpec[] bindings)
    {
        return new BdHighlightPageSpec { stepId = stepId, regions = regions, bindings = bindings };
    }

    private static BdHighlightPageSpec[] BuildBigDataHighlightPageSpecs()
    {
        return new[]
        {
            // Specifications continue below. Regions are intentionally semantic blocks,
            // never the whole teaching screen.
            BuildBigDataOverviewDefinitionHighlights(),
            BuildBigDataOverviewFiveVsHighlights(),
            BuildBigDataClusterHighlights(),
            BuildBigDataHdfsHighlights(),
            BuildBigDataMapReduceHighlights(),
            BuildBigDataSparkHighlights(),
            BuildBigDataMapReduceSparkComparisonHighlights(),
            BuildBigDataSqlHighlights(),
            BuildBigDataNoSqlHighlights(),
            BuildBigDataSqlNoSqlComparisonHighlights(),
            BuildBigDataGraphModelHighlights(),
            BuildBigDataGraphUseCaseHighlights(),
            BuildBigDataPipelineQualityHighlights(),
            BuildBigDataPipelineModelingHighlights(),
            BuildBigDataPipelineDeployHighlights(),
            BuildBigDataTaskRegressionHighlights(),
            BuildBigDataTaskClassificationHighlights(),
            BuildBigDataTaskClusteringHighlights(),
            BuildBigDataTaskComparisonHighlights(),
            BuildBigDataLinearRegressionHighlights(),
            BuildBigDataForestHighlights(),
            BuildBigDataXgBoostHighlights(),
            BuildBigDataRegressionMetricHighlights(),
            BuildBigDataLogisticHighlights(),
            BuildBigDataClassificationTreeHighlights(),
            BuildBigDataClassificationMetricHighlights(),
            BuildBigDataImbalanceHighlights(),
            BuildBigDataKMeansStepHighlights(),
            BuildBigDataScalingHighlights(),
            BuildBigDataElbowHighlights(),
            BuildBigDataClusterInterpretationHighlights(),
            BuildBigDataHonestEvaluationHighlights(),
            BuildBigDataOverfittingHighlights(),
            BuildBigDataMetricSelectionHighlights(),
            BuildBigDataMeasurableRequirementHighlights(),
            BuildBigDataToolSelectionHighlights(),
            BuildBigDataFinalArchitectureHighlights()
        };
    }
}
