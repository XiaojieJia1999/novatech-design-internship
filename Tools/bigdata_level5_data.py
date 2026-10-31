"""Level 5 Big Data curriculum data and rotating assessment variants.

The teaching-point labels BD-01..BD-36 are planning-only identifiers.  They
are deliberately not stored in training.json; runtime data uses stable Yarn
node, segment, and task identifiers instead.
"""

from __future__ import annotations


OBJECTIVE_POINTS = 7.0 / 11.0
FINAL_POINTS = 3.0


def option(option_id, label, feedback):
    return {"optionId": option_id, "label": label, "feedback": feedback}


def choice_payload(question, correct_option_id, correct_feedback, wrong_feedback, options, *, instruction):
    return {
        "instruction": instruction,
        "question": question,
        "correctOptionId": correct_option_id,
        "correctFeedback": correct_feedback,
        "wrongFeedback": wrong_feedback,
        "options": options,
    }


def choice_step(task_id, point_value, base, variant_1, variant_2):
    return {
        "type": "multiple_choice",
        "choiceTask": {
            "taskId": task_id,
            "pointValue": point_value,
            "coachYarnNode": "",
            **base,
        },
        "variants": [
            {"variantIndex": 1, "type": "multiple_choice", "choiceTask": variant_1},
            {"variantIndex": 2, "type": "multiple_choice", "choiceTask": variant_2},
        ],
    }


def data_function(function_id, label, description):
    return {
        "functionId": function_id,
        "label": label,
        "description": description,
        "spritePath": "",
    }


def system_function(function_id, prompt, correct_id, correct_feedback, wrong_feedback):
    return {
        "functionId": function_id,
        "prompt": prompt,
        "correctDataFunctionId": correct_id,
        "correctFeedback": correct_feedback,
        "wrongFeedback": wrong_feedback,
    }


def hotspot_payload(instruction, categories, prompts):
    return {
        "instruction": instruction,
        "dataFunctions": categories,
        "systemFunctions": prompts,
    }


def hotspot_step(task_id, point_value, base, variant_1, variant_2):
    return {
        "type": "hotspot",
        "hotspotTask": {
            "taskId": task_id,
            "pointValue": point_value,
            "coachYarnNode": "",
            **base,
        },
        "variants": [
            {"variantIndex": 1, "type": "hotspot", "hotspotTask": variant_1},
            {"variantIndex": 2, "type": "hotspot", "hotspotTask": variant_2},
        ],
    }


def sequence_card(card_id, label, correct_index, wrong_feedback):
    return {
        "cardId": card_id,
        "label": label,
        "correctIndex": correct_index,
        "wrongPosFeedback": wrong_feedback,
    }


def sequence_payload(instruction, cards):
    return {"instruction": instruction, "cards": cards}


def sequence_step(task_id, point_value, base, variant_1, variant_2):
    return {
        "type": "sequence",
        "sequenceTask": {
            "taskId": task_id,
            "pointValue": point_value,
            "coachYarnNode": "",
            **base,
        },
        "variants": [
            {"variantIndex": 1, "type": "sequence", "sequenceTask": variant_1},
            {"variantIndex": 2, "type": "sequence", "sequenceTask": variant_2},
        ],
    }


def segment(segment_id, title, teaching_node, *task_ids):
    return {
        "segmentId": segment_id,
        "title": title,
        "teachingNode": teaching_node,
        "testTaskIds": list(task_ids),
    }


def objective(objective_id, number, title, learning_objective, transition_text, segments, tests, *, exclude=False):
    return {
        "objectiveId": objective_id,
        "title": title,
        "segments": segments,
        "transitionText": transition_text,
        "tests": tests,
        "objectiveNumber": number,
        "learningObjective": learning_objective,
        "excludeFromMasteryReport": exclude,
    }


def per_task(task_count):
    return OBJECTIVE_POINTS / task_count


def build_choice_tests():
    tests = {}

    tests["choice_bigdata_5vs"] = choice_step(
        "choice_bigdata_5vs",
        per_task(1),
        choice_payload(
            "Which is one of the 5 Vs of Big Data?",
            "A",
            "Correct. Volume is one of the 5 Vs, together with Velocity, Variety, Veracity, and Value.",
            "Recall the five standard dimensions used to describe a Big Data problem.",
            [
                option("A", "A) Volume", "Volume describes the amount of data."),
                option("B", "B) Voltage", "Voltage is an electrical quantity, not one of the 5 Vs."),
                option("C", "C) Version", "Version is not one of the standard 5 Vs."),
                option("D", "D) Visibility", "Visibility is useful, but it is not one of this course's 5 Vs."),
            ],
            instruction="Identify a standard dimension from the five Vs of Big Data.",
        ),
        choice_payload(
            "Which Big Data V describes how quickly records arrive and must be handled?",
            "B",
            "Correct. Velocity describes the arrival and processing speed of data.",
            "Choose the V concerned with speed rather than size, format, trust, or benefit.",
            [
                option("A", "A) Volume", "Volume concerns data size."),
                option("B", "B) Velocity", "Velocity concerns the speed of incoming data."),
                option("C", "C) Variety", "Variety concerns different data formats."),
                option("D", "D) Value", "Value concerns useful outcomes."),
            ],
            instruction="Identify the Big Data V associated with data arrival and handling speed.",
        ),
        choice_payload(
            "Which Big Data V asks whether records are accurate and trustworthy?",
            "C",
            "Correct. Veracity concerns data quality and trustworthiness.",
            "Choose the V concerned with confidence in the data.",
            [
                option("A", "A) Variety", "Variety concerns data formats."),
                option("B", "B) Value", "Value concerns useful outcomes."),
                option("C", "C) Veracity", "Veracity concerns quality and trust."),
                option("D", "D) Velocity", "Velocity concerns arrival speed."),
            ],
            instruction="Identify the Big Data V associated with record accuracy and trustworthiness.",
        ),
    )

    tests["choice_bigdata_hdfs"] = choice_step(
        "choice_bigdata_hdfs",
        per_task(3),
        choice_payload(
            "In Hadoop, HDFS is the part that:",
            "B",
            "Correct. HDFS splits a large file into blocks and distributes them across cluster machines.",
            "Think about distributed file storage rather than model training or visualization.",
            [
                option("A", "A) Trains a classifier", "Model training is not HDFS's role."),
                option("B", "B) Splits a large file into blocks stored across machines", "That is HDFS distributed storage."),
                option("C", "C) Draws analytics charts", "Visualization is handled elsewhere."),
                option("D", "D) Converts labels into numbers", "Feature encoding is not HDFS's role."),
            ],
            instruction="Identify the role of HDFS in a Hadoop system.",
        ),
        choice_payload(
            "A 4 TB log file is stored by HDFS. What happens to the file?",
            "C",
            "Correct. HDFS divides the file into blocks that can be stored on several cluster nodes.",
            "Look for the distributed-file behavior.",
            [
                option("A", "A) It becomes one database row", "HDFS is not a relational table."),
                option("B", "B) It is converted into a trained model", "Storage happens before modeling."),
                option("C", "C) It is divided into blocks across cluster nodes", "That is how HDFS distributes a file."),
                option("D", "D) It must remain on one computer", "HDFS is designed for distributed storage."),
            ],
            instruction="Determine how HDFS stores a 4 TB log file.",
        ),
        choice_payload(
            "Which component provides distributed block storage for the Big Data cluster?",
            "A",
            "Correct. HDFS is the distributed file system in the Hadoop ecosystem.",
            "Separate the storage layer from processing engines and models.",
            [
                option("A", "A) HDFS", "HDFS stores file blocks across the cluster."),
                option("B", "B) Logistic Regression", "That is a classification model."),
                option("C", "C) K-Means", "That is a clustering algorithm."),
                option("D", "D) Cypher", "Cypher is a graph query language."),
            ],
            instruction="Select the cluster component responsible for distributed block storage.",
        ),
    )

    tests["choice_bigdata_mapreduce"] = choice_step(
        "choice_bigdata_mapreduce",
        per_task(3),
        choice_payload(
            "MapReduce processes Big Data by:",
            "B",
            "Correct. Map tasks work on partitions in parallel, then Reduce combines the results.",
            "Look for parallel local work followed by a combined result.",
            [
                option("A", "A) Running every record through one serial task", "That does not use distributed parallelism."),
                option("B", "B) Mapping work across machines, then reducing the partial results", "That is the MapReduce pattern."),
                option("C", "C) Deleting the input after reading it", "MapReduce processes data; deletion is not its defining action."),
                option("D", "D) Storing all data in one spreadsheet", "That does not scale across a cluster."),
            ],
            instruction="Identify how MapReduce organizes data processing.",
        ),
        choice_payload(
            "Several nodes count fault codes in separate log blocks. What should happen next in MapReduce?",
            "D",
            "Correct. Reduce combines the nodes' partial counts into the final total.",
            "The Map phase already produced local results; now select the combining phase.",
            [
                option("A", "A) Repeat the same Map forever", "The partial results still need combining."),
                option("B", "B) Convert the task into K-Means", "This is still a distributed counting job."),
                option("C", "C) Move every raw record to one sensor", "That defeats distributed processing."),
                option("D", "D) Reduce the partial counts into one result", "Reduce combines the mapped results."),
            ],
            instruction="Select the next MapReduce operation after counting fault codes in separate log blocks.",
        ),
        choice_payload(
            "Which description best matches the Map phase?",
            "A",
            "Correct. Map applies the same work to separate data partitions in parallel.",
            "Choose the phase that produces local intermediate results.",
            [
                option("A", "A) Process separate partitions to produce intermediate results", "That is the Map phase."),
                option("B", "B) Display the final dashboard", "Dashboard presentation happens later."),
                option("C", "C) Choose a database schema", "Schema design is a different task."),
                option("D", "D) Label training examples", "Labeling is not the Map phase."),
            ],
            instruction="Identify the work performed during the Map phase.",
        ),
    )

    tests["choice_bigdata_spark"] = choice_step(
        "choice_bigdata_spark",
        per_task(3),
        choice_payload(
            "Why is Apache Spark popular for iterative analytics and machine learning?",
            "B",
            "Correct. Spark can cache and reuse intermediate data in memory, while still using disk when needed.",
            "Choose the processing behavior that helps repeated passes over data.",
            [
                option("A", "A) It is a graph database", "Spark is a processing engine, not a graph database."),
                option("B", "B) It can cache and reuse intermediate data for repeated computations", "That reduces repeated disk work in iterative jobs."),
                option("C", "C) It guarantees every job is faster", "Performance depends on workload and resources."),
                option("D", "D) It replaces all persistent storage", "Spark commonly reads from storage such as HDFS."),
            ],
            instruction="Identify why Spark suits iterative analytics and machine learning.",
        ),
        choice_payload(
            "A model-training job repeatedly scans the same prepared dataset. Which Spark feature is most useful?",
            "C",
            "Correct. Caching the prepared data can speed repeated iterations.",
            "Look for reuse across repeated computations.",
            [
                option("A", "A) Converting the data into a graph", "The task does not require a graph data model."),
                option("B", "B) Sending every record by email", "That is unrelated to distributed analytics."),
                option("C", "C) Caching reusable intermediate data", "Spark can reuse cached partitions across iterations."),
                option("D", "D) Removing the cluster", "The job still needs distributed resources."),
            ],
            instruction="Select a Spark feature suited to repeatedly scanning a training dataset.",
        ),
        choice_payload(
            "Which statement correctly separates HDFS and Spark?",
            "A",
            "Correct. HDFS provides persistent distributed storage; Spark is a processing engine that can read it.",
            "Separate the storage responsibility from the compute responsibility.",
            [
                option("A", "A) HDFS stores distributed blocks; Spark processes data", "This states the two roles accurately."),
                option("B", "B) Spark is only a file-replication service", "Spark is primarily a processing engine."),
                option("C", "C) HDFS trains machine-learning models", "HDFS stores data rather than training models."),
                option("D", "D) They cannot be used together", "Spark commonly reads data stored in HDFS."),
            ],
            instruction="Distinguish the roles of HDFS and Spark.",
        ),
    )

    tests["choice_bigdata_sql"] = choice_step(
        "choice_bigdata_sql",
        per_task(2),
        choice_payload(
            "A relational SQL database mainly stores data in:",
            "A",
            "Correct. Relational databases organize structured records in tables with rows and columns.",
            "Think about the relational data model.",
            [
                option("A", "A) Tables with rows and columns", "That is the relational model."),
                option("B", "B) Only node-edge diagrams", "That describes a graph representation."),
                option("C", "C) Only unstructured image files", "SQL databases are centered on structured records."),
                option("D", "D) Unnamed byte blocks with no schema", "That is not the relational table model."),
            ],
            instruction="Identify how a relational SQL database organizes stored data.",
        ),
        choice_payload(
            "Which storage model best fits structured orders with fixed fields and exact queries?",
            "D",
            "Correct. A relational SQL table is a natural fit for fixed structured records and exact queries.",
            "Choose the model built around a defined table schema.",
            [
                option("A", "A) K-Means", "K-Means is an analysis algorithm, not a database model."),
                option("B", "B) HDFS blocks only", "Distributed files do not provide the requested relational query model."),
                option("C", "C) A confusion matrix", "That is an evaluation summary."),
                option("D", "D) Relational SQL tables", "The fixed schema and exact queries fit SQL."),
            ],
            instruction="Select a storage model for structured orders with fixed fields and exact queries.",
        ),
        choice_payload(
            "Rows, columns, primary keys, and a fixed schema are most closely associated with:",
            "B",
            "Correct. Those are core relational database concepts.",
            "Choose the database family organized as structured tables.",
            [
                option("A", "A) Clustering", "Clustering discovers groups; it is not a database family."),
                option("B", "B) SQL databases", "SQL databases use relational tables and schemas."),
                option("C", "C) Spark caching", "Caching is a processing behavior."),
                option("D", "D) MapReduce", "MapReduce is a processing pattern."),
            ],
            instruction="Identify the database model described by rows, columns, primary keys, and a fixed schema.",
        ),
    )

    tests["choice_bigdata_graph_model"] = choice_step(
        "choice_bigdata_graph_model",
        per_task(2),
        choice_payload(
            "A graph database stores data as:",
            "B",
            "Correct. Graphs represent things as nodes, connections as relationships, and details as properties.",
            "Think about entities, their connections, and attached details.",
            [
                option("A", "A) Only tables", "Tables are the relational model."),
                option("B", "B) Nodes, relationships, and properties", "Those are the core graph elements."),
                option("C", "C) Only numeric arrays", "Graphs can store many property types and connections."),
                option("D", "D) Only image files", "A graph database is not an image-only store."),
            ],
            instruction="Identify the elements used to represent data in a graph database.",
        ),
        choice_payload(
            "In a factory graph, a Machine is a node and FEEDS is a:",
            "C",
            "Correct. FEEDS represents a relationship between two nodes.",
            "Choose the graph element that connects nodes.",
            [
                option("A", "A) Metric", "A metric evaluates a model; it is not a graph connection."),
                option("B", "B) Cluster center", "That belongs to K-Means."),
                option("C", "C) Relationship", "A relationship is an edge between nodes."),
                option("D", "D) File block", "That belongs to distributed file storage."),
            ],
            instruction="Identify the role of FEEDS in the factory's graph model.",
        ),
        choice_payload(
            "A batch number attached to a Batch node is a graph:",
            "D",
            "Correct. The batch number is a property describing the node.",
            "Choose the graph element used for details about a node or relationship.",
            [
                option("A", "A) Reduce phase", "Reduce belongs to MapReduce."),
                option("B", "B) Class label", "A class label is a machine-learning target."),
                option("C", "C) Relationship path", "A path is a chain of relationships."),
                option("D", "D) Property", "Properties store details on graph elements."),
            ],
            instruction="Identify how a batch number is represented on a Batch node.",
        ),
    )

    tests["choice_bigdata_graph_use"] = choice_step(
        "choice_bigdata_graph_use",
        per_task(2),
        choice_payload(
            "Which question is best answered by a graph database?",
            "B",
            "Correct. Tracing downstream impact is a relationship-heavy, multi-hop question.",
            "Choose the question centered on connections and paths.",
            [
                option("A", "A) What is the average weight?", "A simple aggregate fits a table or analytics query."),
                option("B", "B) If pump A fails, which downstream stations are affected?", "This follows relationships through the system."),
                option("C", "C) What is the maximum temperature?", "A simple aggregate does not require a graph."),
                option("D", "D) How many rows are in one table?", "That is a direct table query."),
            ],
            instruction="Select a query suited to a graph database.",
        ),
        choice_payload(
            "A factory must trace fault cascades and find the hub machine connecting many others. Best approach?",
            "B",
            "Correct. Model machines as nodes and connections as relationships, then analyze the graph.",
            "Look for the model designed for connectivity and multi-hop impact.",
            [
                option("A", "A) Store only one average value", "An average loses the connection structure."),
                option("B", "B) Use a graph database and analyze connectivity", "Graph structure supports paths, hubs, and cascades."),
                option("C", "C) Use Linear Regression", "Regression predicts numbers; it does not model relationship paths."),
                option("D", "D) Use a timer", "A timer does not represent dependency structure."),
            ],
            instruction="Select an approach for tracing fault cascades and finding connected hub machines.",
        ),
        choice_payload(
            "Which task does not need a graph database?",
            "B",
            "Correct. Computing one sensor's average is a simple aggregate without relationship traversal.",
            "Choose the task that does not depend on connected paths.",
            [
                option("A", "A) Friend-of-friend recommendations", "This depends on multi-hop relationships."),
                option("B", "B) Computing the average temperature of one sensor", "A table or time-series query can handle this aggregate."),
                option("C", "C) Fraud-ring detection", "Fraud rings depend on connections among entities."),
                option("D", "D) Supply-chain dependency tracing", "Dependency tracing is relationship-heavy."),
            ],
            instruction="Identify a task that does not require a graph database.",
        ),
    )

    tests["choice_bigdata_tree_ensembles"] = choice_step(
        "choice_bigdata_tree_ensembles",
        per_task(2),
        choice_payload(
            "How does XGBoost differ from Random Forest?",
            "B",
            "Correct. XGBoost adds trees sequentially to reduce the current ensemble error; Random Forest aggregates many randomized trees.",
            "Separate sequential boosting from aggregating randomized trees.",
            [
                option("A", "A) They build exactly the same ensemble", "Their training strategies differ."),
                option("B", "B) XGBoost builds sequentially; Random Forest aggregates randomized trees", "This is the key distinction."),
                option("C", "C) Random Forest is only for clustering", "Random Forest supports regression and classification."),
                option("D", "D) XGBoost cannot model nonlinear patterns", "Boosted trees can model nonlinear patterns."),
            ],
            instruction="Compare how XGBoost and Random Forest construct tree ensembles.",
        ),
        choice_payload(
            "Which model builds new trees to reduce errors left by the current ensemble?",
            "C",
            "Correct. XGBoost uses sequential boosting to reduce the current loss.",
            "Choose the sequential boosted-tree model.",
            [
                option("A", "A) Linear Regression", "Linear Regression fits a linear relationship."),
                option("B", "B) K-Means", "K-Means clusters unlabeled data."),
                option("C", "C) XGBoost", "XGBoost adds trees sequentially."),
                option("D", "D) HDFS", "HDFS is distributed storage."),
            ],
            instruction="Identify an ensemble method from its tree-building process.",
        ),
        choice_payload(
            "Which statement best describes Random Forest?",
            "A",
            "Correct. Random Forest aggregates predictions from many trees built with randomized samples and features.",
            "Choose the ensemble that combines many randomized trees.",
            [
                option("A", "A) It aggregates many randomized decision trees", "That is the Random Forest strategy."),
                option("B", "B) It stores file blocks across a cluster", "That is HDFS."),
                option("C", "C) It only finds unlabeled groups", "That describes clustering."),
                option("D", "D) It is always a straight line", "A forest models nonlinear relationships."),
            ],
            instruction="Select the description of Random Forest's ensemble strategy.",
        ),
    )

    tests["choice_bigdata_regression_metric"] = choice_step(
        "choice_bigdata_regression_metric",
        per_task(2),
        choice_payload(
            "Which is a correct metric for regression?",
            "A",
            "Correct. RMSE and MAE measure error in numeric predictions.",
            "Regression needs a metric for numeric prediction error.",
            [
                option("A", "A) RMSE or MAE", "Both measure numeric prediction error."),
                option("B", "B) Recall only", "Recall is a classification metric."),
                option("C", "C) Number of clusters", "That is not a regression error metric."),
                option("D", "D) Graph path length only", "That evaluates graph structure, not regression predictions."),
            ],
            instruction="Select a metric used to evaluate regression predictions.",
        ),
        choice_payload(
            "Which metric gives larger numeric errors more influence by squaring them?",
            "D",
            "Correct. RMSE is based on squared errors and is sensitive to large misses.",
            "Choose the regression metric built from squared error.",
            [
                option("A", "A) Precision", "Precision is a classification metric."),
                option("B", "B) Recall", "Recall is a classification metric."),
                option("C", "C) Silhouette", "Silhouette evaluates clustering separation."),
                option("D", "D) RMSE", "RMSE is derived from squared prediction errors."),
            ],
            instruction="Compare regression metrics by how they weight large errors.",
        ),
        choice_payload(
            "Which metric reports the average absolute size of regression errors?",
            "B",
            "Correct. MAE averages the absolute prediction errors.",
            "Choose the metric based on absolute error magnitude.",
            [
                option("A", "A) F1", "F1 combines classification precision and recall."),
                option("B", "B) MAE", "MAE is mean absolute error."),
                option("C", "C) Accuracy", "Accuracy measures classification correctness."),
                option("D", "D) Cluster count", "Cluster count is not a regression metric."),
            ],
            instruction="Identify the regression metric based on absolute prediction errors.",
        ),
    )

    tests["choice_bigdata_logistic"] = choice_step(
        "choice_bigdata_logistic",
        per_task(4),
        choice_payload(
            "Logistic Regression actually performs:",
            "A",
            "Correct. Despite its name, Logistic Regression predicts class probability for classification.",
            "Focus on the type of output rather than the word Regression in the name.",
            [
                option("A", "A) Classification using a class probability", "That is Logistic Regression's role."),
                option("B", "B) Unsupervised clustering", "Logistic Regression needs labeled classes."),
                option("C", "C) Distributed file storage", "That is unrelated to classification."),
                option("D", "D) Graph traversal", "That is a database query task."),
            ],
            instruction="Identify the prediction task performed by Logistic Regression.",
        ),
        choice_payload(
            "A Logistic Regression model returns failure probability 0.82. With threshold 0.50, the label is:",
            "C",
            "Correct. Because 0.82 exceeds 0.50, the model assigns the positive failure class.",
            "Compare the probability with the decision threshold.",
            [
                option("A", "A) A numeric regression target only", "The probability is being converted into a class."),
                option("B", "B) An unlabeled cluster", "This is supervised classification."),
                option("C", "C) Failure / positive class", "The probability is above the threshold."),
                option("D", "D) No prediction", "A threshold produces a class label."),
            ],
            instruction="Apply the stated decision threshold to a Logistic Regression failure probability.",
        ),
        choice_payload(
            "Which model is a simple, explainable classifier that outputs a class probability?",
            "B",
            "Correct. Logistic Regression is a common explainable probability-based classifier.",
            "Choose the classifier whose name can be misleading.",
            [
                option("A", "A) K-Means", "K-Means is unsupervised clustering."),
                option("B", "B) Logistic Regression", "It predicts class probabilities."),
                option("C", "C) HDFS", "HDFS is distributed storage."),
                option("D", "D) MapReduce", "MapReduce is distributed processing."),
            ],
            instruction="Select a classifier that fits the stated probability and explanation needs.",
        ),
    )

    tests["choice_bigdata_explainability"] = choice_step(
        "choice_bigdata_explainability",
        per_task(4),
        choice_payload(
            "Logistic Regression and XGBoost meet the same held-out performance and latency requirements. Managers must understand why. Choose:",
            "B",
            "Correct. With relevant requirements met equally, the more explainable Logistic Regression is the better fit.",
            "The models already meet the required performance; now use the stated explainability need.",
            [
                option("A", "A) XGBoost because it is always better", "No model is always better, and performance is already tied here."),
                option("B", "B) Logistic Regression because it is more explainable", "Explainability is the deciding requirement."),
                option("C", "C) K-Means because it uses no labels", "The task is supervised classification."),
                option("D", "D) HDFS because it stores blocks", "Storage does not replace a classifier."),
            ],
            instruction="Select a classifier for managers who need explanations when both models meet performance requirements.",
        ),
        choice_payload(
            "Two classifiers meet the same required recall, false-positive rate, and response time. Auditors need a clear explanation. Prefer:",
            "A",
            "Correct. The explainable model is preferred when the required performance is already matched.",
            "Use the additional auditability requirement to decide.",
            [
                option("A", "A) The simpler explainable Logistic Regression model", "It meets the metrics and better supports explanation."),
                option("B", "B) The most complex model automatically", "Complexity alone is not a benefit."),
                option("C", "C) A random cluster assignment", "That is not a supervised classifier."),
                option("D", "D) The storage layer", "A storage layer is not a classification model."),
            ],
            instruction="Select a classifier that meets both the performance and auditability requirements.",
        ),
        choice_payload(
            "When should explainability break a tie between two classifiers?",
            "D",
            "Correct. Explainability can decide after both models meet the relevant validated requirements.",
            "Do not ignore required performance; apply explainability after the valid comparison.",
            [
                option("A", "A) Before checking either model on test data", "The comparison must be validated first."),
                option("B", "B) Whenever one model has a longer name", "Names do not determine suitability."),
                option("C", "C) Only when the data is unlabeled", "Unlabeled data would be a clustering setting."),
                option("D", "D) After both meet the relevant held-out metrics and constraints", "Then explainability is a valid selection condition."),
            ],
            instruction="Decide when explainability is an appropriate criterion for choosing between classifiers.",
        ),
    )

    tests["choice_bigdata_classification_metrics"] = choice_step(
        "choice_bigdata_classification_metrics",
        per_task(4),
        choice_payload(
            "Which is a correct metric set for classification?",
            "A",
            "Correct. Accuracy, precision, recall, and F1 are classification metrics.",
            "Choose metrics based on predicted labels and class outcomes.",
            [
                option("A", "A) Accuracy, precision, recall, and F1", "These evaluate classification results."),
                option("B", "B) RMSE only", "RMSE is mainly a regression error metric."),
                option("C", "C) Number of HDFS blocks", "That describes storage, not classifier quality."),
                option("D", "D) Elbow value only", "The elbow method is used with clustering."),
            ],
            instruction="Select metrics used to evaluate classification predictions.",
        ),
        choice_payload(
            "Which metric asks: of all actual failures, how many did the classifier detect?",
            "C",
            "Correct. Recall measures the fraction of actual positive cases detected.",
            "Focus on coverage of the actual failure class.",
            [
                option("A", "A) MAE", "MAE measures regression error."),
                option("B", "B) Silhouette", "Silhouette evaluates clustering."),
                option("C", "C) Recall", "Recall measures detected actual positives."),
                option("D", "D) R-squared", "R-squared is a regression metric."),
            ],
            instruction="Identify the metric that measures detection among actual failures.",
        ),
        choice_payload(
            "Which metric asks: of all failure alerts, how many were truly failures?",
            "B",
            "Correct. Precision measures the fraction of positive predictions that are correct.",
            "Focus on the reliability of issued positive alerts.",
            [
                option("A", "A) Recall", "Recall starts from actual failures."),
                option("B", "B) Precision", "Precision starts from predicted failures."),
                option("C", "C) RMSE", "RMSE measures numeric error."),
                option("D", "D) Cluster count", "Cluster count is not alert correctness."),
            ],
            instruction="Identify the metric that measures correct detections among failure alerts.",
        ),
    )

    tests["choice_bigdata_imbalance"] = choice_step(
        "choice_bigdata_imbalance",
        per_task(4),
        choice_payload(
            "A classifier is 99% accurate but misses almost all rare failures. What is wrong?",
            "B",
            "Correct. Class imbalance makes accuracy misleading; failure recall and the confusion matrix expose the problem.",
            "Look at performance on the rare class, not only overall accuracy.",
            [
                option("A", "A) Nothing; 99% accuracy proves success", "It may simply predict the majority class."),
                option("B", "B) Class imbalance hides very poor failure recall", "This is the core issue."),
                option("C", "C) The data has too many graph relationships", "That does not explain the classifier result."),
                option("D", "D) RMSE must replace every classification metric", "RMSE is not the main fix for this classification problem."),
            ],
            instruction="Assess a classifier with high overall accuracy but poor detection of rare failures.",
        ),
        choice_payload(
            "Only 1% of products are defective. A model predicts every product as good. Its accuracy is about:",
            "A",
            "Correct. Accuracy can be about 99% even though defect recall is 0%.",
            "Use the class proportions and notice that no defect is detected.",
            [
                option("A", "A) 99%, but defect recall is 0%", "This shows why accuracy is misleading."),
                option("B", "B) 0%, and recall is 100%", "The majority predictions are correct but defects are missed."),
                option("C", "C) 50%, because there are two classes", "Class proportions are not balanced."),
                option("D", "D) Impossible to calculate anything", "The class proportion is enough for this simple case."),
            ],
            instruction="Calculate accuracy when a classifier predicts every product as good.",
        ),
        choice_payload(
            "For rare safety failures, which result deserves the closest attention?",
            "D",
            "Correct. Failure-class recall shows whether actual rare failures are being detected.",
            "Choose the metric tied to missed failures.",
            [
                option("A", "A) The number of database columns", "That does not measure failure detection."),
                option("B", "B) HDFS replication factor", "That measures storage redundancy."),
                option("C", "C) Overall accuracy alone", "Accuracy alone can hide missed rare failures."),
                option("D", "D) Recall for the failure class", "It directly measures detected actual failures."),
            ],
            instruction="Select the evaluation result most relevant to rare safety failures.",
        ),
    )

    tests["choice_bigdata_scaling"] = choice_step(
        "choice_bigdata_scaling",
        per_task(2),
        choice_payload(
            "Why scale features before K-Means?",
            "B",
            "Correct. Without scaling, a large-range feature can dominate the distance calculation.",
            "K-Means groups by distance, so compare feature ranges.",
            [
                option("A", "A) To assign class labels", "K-Means is unsupervised."),
                option("B", "B) So one large-range feature does not dominate distance", "Scaling balances the distance contribution."),
                option("C", "C) To store HDFS replicas", "That is unrelated to clustering distance."),
                option("D", "D) To create graph relationships", "Graph modeling is a different task."),
            ],
            instruction="Identify the purpose of feature scaling before K-Means.",
        ),
        choice_payload(
            "Vibration ranges from 0 to 10,000 while oil ratio ranges from 0 to 1. Before K-Means, do what?",
            "C",
            "Correct. Scale the features so vibration magnitude does not overwhelm the distance.",
            "The two features use very different numeric ranges.",
            [
                option("A", "A) Remove the smaller-range feature", "The feature may still contain useful information."),
                option("B", "B) Convert the task to classification", "The data is still unlabeled clustering data."),
                option("C", "C) Scale the feature values", "Scaling makes distance contributions comparable."),
                option("D", "D) Duplicate every record", "Duplication does not fix feature scale."),
            ],
            instruction="Choose how to prepare features with very different ranges for K-Means.",
        ),
        choice_payload(
            "What can happen when K-Means uses unscaled features?",
            "A",
            "Correct. The largest numeric range can control the distance and distort the groups.",
            "Recall that K-Means assigns points using distance.",
            [
                option("A", "A) One feature can dominate the grouping", "This is the scaling problem."),
                option("B", "B) Labels appear automatically", "K-Means remains unlabeled."),
                option("C", "C) HDFS loses every replica", "That is unrelated to feature scale."),
                option("D", "D) SQL tables become graph nodes", "Database models are unrelated here."),
            ],
            instruction="Identify a possible effect of using unscaled features in K-Means.",
        ),
    )

    tests["choice_bigdata_overfitting"] = choice_step(
        "choice_bigdata_overfitting",
        per_task(1),
        choice_payload(
            "A model scores 0.99 on training data but 0.70 on unseen test data. Best action?",
            "B",
            "Correct. The gap signals overfitting; reduce it and validate again on unseen data.",
            "Compare training performance with generalization to unseen data.",
            [
                option("A", "A) Deploy immediately", "The unseen-data result is not ready."),
                option("B", "B) Reduce overfitting and re-evaluate", "Cross-validation, regularization, simpler models, or more data may help."),
                option("C", "C) Keep testing on the training data", "That does not measure generalization."),
                option("D", "D) Delete the test set", "The test set is needed for honest evaluation."),
            ],
            instruction="Choose a response to a large gap between training and unseen-test performance.",
        ),
        choice_payload(
            "Training error keeps falling while validation error begins rising. This suggests:",
            "C",
            "Correct. The model is fitting training-specific detail and overfitting.",
            "Look for the pattern where generalization gets worse while training improves.",
            [
                option("A", "A) Perfect generalization", "Validation performance is getting worse."),
                option("B", "B) HDFS replication", "This is a model-evaluation pattern."),
                option("C", "C) Overfitting", "The train-validation gap is widening."),
                option("D", "D) Unsupervised clustering", "The pattern does not identify a task type."),
            ],
            instruction="Interpret falling training error alongside rising validation error.",
        ),
        choice_payload(
            "Which action can help reduce overfitting?",
            "A",
            "Correct. A simpler model, regularization, cross-validation, or more representative data can help.",
            "Choose a method that improves generalization rather than memorizing the same data.",
            [
                option("A", "A) Use regularization and validate with cross-validation", "These are standard overfitting controls."),
                option("B", "B) Evaluate only on training data", "That hides poor generalization."),
                option("C", "C) Increase complexity without checking", "More complexity can worsen overfitting."),
                option("D", "D) Remove every difficult example", "That can make the data less representative."),
            ],
            instruction="Select a method for reducing model overfitting.",
        ),
    )

    tests["choice_bigdata_requirement"] = choice_step(
        "choice_bigdata_requirement",
        per_task(2),
        choice_payload(
            "Need: 'warn before a machine fails.' Which is the best measurable requirement?",
            "B",
            "Correct. It states a prediction horizon, metrics, thresholds, and held-out evaluation data.",
            "Choose the option that can be objectively tested.",
            [
                option("A", "A) Predict failures accurately", "Accurately has no measurable threshold."),
                option("B", "B) Predict failure at least 24 h ahead with recall >= 90% and false-positive rate <= 5% on time-separated held-out data", "The requirement is measurable and testable."),
                option("C", "C) Use XGBoost", "A technology choice is not the complete performance requirement."),
                option("D", "D) Make a useful dashboard", "Useful is not measurable here."),
            ],
            instruction="Select a measurable requirement for warning before a machine failure.",
        ),
        choice_payload(
            "Which analytics requirement is measurable?",
            "D",
            "Correct. It defines the target, horizon, metric threshold, and evaluation data.",
            "Choose the statement with quantities and a test condition.",
            [
                option("A", "A) Detect defects well", "Well has no threshold."),
                option("B", "B) Use a modern model", "Modern does not define required performance."),
                option("C", "C) Avoid too many alerts", "Too many has no measurable limit."),
                option("D", "D) Detect defects 30 min before inspection with recall >= 92% on held-out production weeks", "This can be tested objectively."),
            ],
            instruction="Select an analytics requirement that can be verified through testing.",
        ),
        choice_payload(
            "A requirement says 'few false alarms.' What is missing?",
            "C",
            "Correct. The allowable false-positive rate and evaluation data must be defined.",
            "Make the vague quality measurable and testable.",
            [
                option("A", "A) A database brand only", "A brand does not define acceptable false alarms."),
                option("B", "B) A larger screen", "Display size is unrelated to the metric."),
                option("C", "C) A numeric false-positive threshold and test set", "These make the requirement testable."),
                option("D", "D) More training epochs only", "Training procedure is not the missing requirement."),
            ],
            instruction="Identify what makes a false-alarm requirement measurable.",
        ),
    )

    return tests


def nosql_categories():
    return [
        data_function("key_value", "Key-value", "Fast lookup by a key; Redis is a common example."),
        data_function("document", "Document", "Flexible JSON-like records; MongoDB is a common example."),
        data_function("column_family", "Column-family", "Wide, sparse rows at large scale; Cassandra is a common example."),
        data_function("graph", "Graph", "Nodes and relationships for connected questions; Neo4j is a common example."),
    ]


def task_categories():
    return [
        data_function("regression", "Regression", "Predict a numeric value."),
        data_function("classification", "Classification", "Predict a known label or category."),
        data_function("clustering", "Clustering", "Discover groups in unlabeled data."),
    ]


def tool_categories():
    return [
        data_function("hdfs_spark", "HDFS + Spark", "Distributed storage plus large-scale processing."),
        data_function("graph_db", "Graph database", "Connected entities, paths, dependencies, and relationship queries."),
        data_function("regression", "Regression", "Predict a continuous numeric value."),
        data_function("kmeans", "K-Means", "Find groups in unlabeled feature data."),
    ]


def build_hotspot_tests():
    tests = {}
    tests["hotspot_bigdata_nosql_families"] = hotspot_step(
        "hotspot_bigdata_nosql_families",
        per_task(2),
        hotspot_payload(
            "Match each NoSQL example to its database family.",
            nosql_categories(),
            [
                system_function("redis_lookup", "Fast lookup in Redis", "key_value", "Correct. Redis is a key-value store.", "Choose the family organized around key-to-value lookup."),
                system_function("mongo_json", "JSON-like records in MongoDB", "document", "Correct. MongoDB is a document database.", "Choose the family that stores flexible documents."),
                system_function("cassandra_wide", "Wide rows in Cassandra", "column_family", "Correct. Cassandra is a column-family database.", "Choose the family designed for wide, sparse rows."),
                system_function("neo4j_links", "Connected data in Neo4j", "graph", "Correct. Neo4j is a graph database.", "Choose the family centered on nodes and relationships."),
            ],
        ),
        hotspot_payload(
            "Match each data shape to the NoSQL family that fits it.",
            nosql_categories(),
            [
                system_function("session_token", "Session token -> current cart", "key_value", "Correct. A direct key lookup fits key-value storage.", "Look for a direct key-to-value access pattern."),
                system_function("machine_doc", "Machine record with optional JSON fields", "document", "Correct. Flexible JSON-like records fit document storage.", "Look for flexible document structure."),
                system_function("telemetry_wide", "Sparse telemetry columns at huge scale", "column_family", "Correct. Wide sparse records fit column-family storage.", "Look for a wide scalable column-oriented data model."),
                system_function("supplier_path", "Supplier-to-part-to-batch connections", "graph", "Correct. Relationship paths fit graph storage.", "Look for connected multi-hop questions."),
            ],
        ),
        hotspot_payload(
            "Match each storage need to its NoSQL family.",
            nosql_categories(),
            [
                system_function("fast_cache", "Read one cached value by its ID", "key_value", "Correct. Key-value storage supports fast keyed access.", "Choose the simplest keyed lookup model."),
                system_function("flex_profile", "Store profiles whose fields can vary", "document", "Correct. Document records allow flexible fields.", "Choose the JSON-like record model."),
                system_function("large_sparse", "Store very large sparse measurement rows", "column_family", "Correct. Column-family stores fit wide sparse data.", "Choose the family built for wide scalable rows."),
                system_function("dependency_query", "Trace dependencies through several connected assets", "graph", "Correct. Graph traversal fits dependency paths.", "Choose the relationship-first model."),
            ],
        ),
    )

    tests["hotspot_bigdata_tasks"] = hotspot_step(
        "hotspot_bigdata_tasks",
        per_task(1),
        hotspot_payload(
            "Match each analytics question to regression, classification, or clustering.",
            task_categories(),
            [
                system_function("packet_weight", "Predict packet weight in grams", "regression", "Correct. Weight is a numeric output.", "A continuous number calls for regression."),
                system_function("good_burnt", "Decide Good or Burnt", "classification", "Correct. Good/Burnt is a known label.", "A known category calls for classification."),
                system_function("machine_groups", "Group similar machines with no labels", "clustering", "Correct. Unlabeled grouping is clustering.", "No labels and unknown groups call for clustering."),
                system_function("energy_kwh", "Predict tomorrow's energy use in kWh", "regression", "Correct. Energy use is numeric.", "A numeric forecast calls for regression."),
                system_function("motor_fail", "Predict Fail or No Fail", "classification", "Correct. Fail/No Fail is a label.", "A known category calls for classification."),
            ],
        ),
        hotspot_payload(
            "Match each prediction or grouping task to regression, classification, or clustering.",
            task_categories(),
            [
                system_function("cycle_time", "Predict cycle time in seconds", "regression", "Correct. Time is numeric.", "Choose regression for a numeric target."),
                system_function("quality_grade", "Predict Pass or Reject", "classification", "Correct. Pass/Reject is a label.", "Choose classification for a known label."),
                system_function("unknown_patterns", "Discover behavior groups without labels", "clustering", "Correct. This is unlabeled grouping.", "Choose clustering when groups are not pre-labeled."),
                system_function("temperature_value", "Predict temperature in degrees Celsius", "regression", "Correct. Temperature is numeric.", "Choose regression for a number."),
                system_function("alarm_type", "Predict one of three known alarm types", "classification", "Correct. The output is one known class.", "Choose classification for known categories."),
            ],
        ),
        hotspot_payload(
            "Match each factory analysis to regression, classification, or clustering.",
            task_categories(),
            [
                system_function("remaining_life", "Estimate remaining life in hours", "regression", "Correct. Remaining life is a number.", "Choose the numeric prediction task."),
                system_function("surface_label", "Label a surface as Normal or Scratched", "classification", "Correct. The output is a known category.", "Choose the label prediction task."),
                system_function("unlabeled_batches", "Find natural groups of unlabeled batches", "clustering", "Correct. Natural unlabeled groups require clustering.", "Choose the unsupervised grouping task."),
                system_function("demand_value", "Forecast demand in units", "regression", "Correct. Demand is numeric.", "Choose regression for a numeric forecast."),
                system_function("maintenance_class", "Predict Low, Medium, or High maintenance risk", "classification", "Correct. Risk level is a known class.", "Choose classification for a category."),
            ],
        ),
    )

    tests["hotspot_bigdata_tool_selection"] = hotspot_step(
        "hotspot_bigdata_tool_selection",
        per_task(2),
        hotspot_payload(
            "Match each storage, relationship-query, prediction, or grouping problem to a Big Data tool.",
            tool_categories(),
            [
                system_function("logs_50tb", "Store and process 50 TB of raw logs", "hdfs_spark", "Correct. HDFS stores distributed blocks and Spark processes them at scale.", "Choose distributed storage plus processing."),
                system_function("supplier_batch", "Trace which supplier part entered a failed batch", "graph_db", "Correct. This is a relationship path.", "Choose the relationship-first database."),
                system_function("weight_exact", "Predict exact packet weight", "regression", "Correct. The output is numeric.", "Choose the numeric prediction method."),
                system_function("behavior_groups", "Group machines by behavior with no labels", "kmeans", "Correct. K-Means discovers unlabeled groups.", "Choose the unlabeled grouping method."),
            ],
        ),
        hotspot_payload(
            "Match the log-analysis, dependency-tracing, forecasting, and grouping needs to suitable methods.",
            tool_categories(),
            [
                system_function("distributed_events", "Analyze years of event logs across a cluster", "hdfs_spark", "Correct. Distributed storage and processing fit this scale.", "Choose the cluster-scale data path."),
                system_function("downstream_links", "Follow downstream machine dependencies", "graph_db", "Correct. Dependency traversal fits a graph database.", "Choose the relationship query tool."),
                system_function("energy_number", "Forecast tomorrow's energy consumption", "regression", "Correct. This is numeric prediction.", "Choose the numeric analytics task."),
                system_function("unknown_machine_types", "Discover unknown machine behavior groups", "kmeans", "Correct. This is unlabeled clustering.", "Choose the method for unknown groups."),
            ],
        ),
        hotspot_payload(
            "Match each data-processing or analysis task to HDFS and Spark, a graph database, regression, or K-Means.",
            tool_categories(),
            [
                system_function("large_history", "Process a very large sensor history in parallel", "hdfs_spark", "Correct. HDFS and Spark provide cluster-scale storage and compute.", "Choose distributed storage and processing."),
                system_function("fraud_ring", "Find connected entities in a suspicious ring", "graph_db", "Correct. Connected paths fit a graph database.", "Choose the relationship-first model."),
                system_function("numeric_output", "Predict a continuous output value", "regression", "Correct. Regression predicts numbers.", "Choose the numeric prediction task."),
                system_function("unlabeled_segments", "Find segments when no labels exist", "kmeans", "Correct. K-Means is an unlabeled grouping method.", "Choose the clustering method."),
            ],
        ),
    )
    return tests


def pipeline_cards(prefix, labels):
    feedback = [
        "Define the decision target and success metric before preparing data.",
        "Collect and validate the relevant data before modeling.",
        "Reserve unseen test data before fitting data-driven transformations.",
        "Fit cleaning and feature transformations using training data only.",
        "Train and tune using the training data and cross-validation.",
        "Use the held-out test set once for the final unbiased check.",
        "Deploy only after evaluation, then monitor live performance and data.",
    ]
    return [
        sequence_card(f"{prefix}_{index}", label, index, feedback[index])
        for index, label in enumerate(labels)
    ]


def kmeans_cards(prefix, labels):
    feedback = [
        "Choose the number of clusters before running this simplified K-Means sequence.",
        "Place the initial centers after choosing K.",
        "Assign each point to its nearest center before moving the centers.",
        "Move each center to the mean of its assigned points.",
        "Repeat assignment and movement until the centers stabilize.",
    ]
    return [
        sequence_card(f"{prefix}_{index}", label, index, feedback[index])
        for index, label in enumerate(labels)
    ]


def build_sequence_tests():
    return {
        "sequence_bigdata_pipeline": sequence_step(
            "sequence_bigdata_pipeline",
            per_task(1),
            sequence_payload(
                "Order an analytics project while keeping the final test set unseen.",
                pipeline_cards("base", [
                    "Define the target and success metric",
                    "Collect and validate relevant data",
                    "Reserve a held-out test set",
                    "Fit cleaning and feature transforms on training data",
                    "Train and tune with cross-validation",
                    "Evaluate once on the held-out test set",
                    "Deploy and monitor live performance",
                ]),
            ),
            sequence_payload(
                "Order a predictive-maintenance analytics workflow.",
                pipeline_cards("v1", [
                    "Define the failure target and required metric",
                    "Collect and validate machine history",
                    "Reserve later records as held-out test data",
                    "Fit cleaning and features on training records",
                    "Train and tune using cross-validation",
                    "Check once on the held-out period",
                    "Deploy the alert and monitor drift",
                ]),
            ),
            sequence_payload(
                "Order a quality-classification analytics workflow.",
                pipeline_cards("v2", [
                    "Define the defect label and metric",
                    "Collect and validate production records",
                    "Reserve an unseen test partition",
                    "Fit preprocessing on training records",
                    "Train and tune the classifier",
                    "Evaluate once on the held-out records",
                    "Deploy and monitor quality performance",
                ]),
            ),
        ),
        "sequence_bigdata_kmeans": sequence_step(
            "sequence_bigdata_kmeans",
            per_task(2),
            sequence_payload(
                "Order the simplified K-Means steps.",
                kmeans_cards("base", [
                    "Choose K",
                    "Place K initial centers",
                    "Assign each point to the nearest center",
                    "Move each center to the mean",
                    "Repeat until the centers stabilize",
                ]),
            ),
            sequence_payload(
                "Order K-Means for unlabeled machine records.",
                kmeans_cards("v1", [
                    "Choose the number of machine groups K",
                    "Initialize K group centers",
                    "Assign every machine to its nearest center",
                    "Update centers to the assigned means",
                    "Repeat assignment and update until stable",
                ]),
            ),
            sequence_payload(
                "Order K-Means for unlabeled production batches.",
                kmeans_cards("v2", [
                    "Choose the batch-group count K",
                    "Place K starting centers",
                    "Assign batches to the nearest center",
                    "Recalculate each center as a mean",
                    "Repeat until assignments and centers settle",
                ]),
            ),
        ),
    }


def assembly_module(module_id, label, description, required, missing, outputs, inputs):
    return {
        "moduleId": module_id,
        "label": label,
        "description": description,
        "isRequired": required,
        "missingFeedback": missing,
        "outputPorts": [{"portId": port_id, "portLabel": text} for port_id, text in outputs],
        "inputPorts": [{"portId": port_id, "portLabel": text} for port_id, text in inputs],
    }


def edge(source, source_port, target, target_port, feedback):
    return {
        "fromModuleId": source,
        "fromPortId": source_port,
        "toModuleId": target,
        "toPortId": target_port,
        "feedback": feedback,
    }


def platform_payload(prefix, source_label, database_label, dashboard_label, distractor_a, distractor_b, instruction):
    ids = {name: f"{prefix}{name}" for name in ("sources", "hdfs", "spark", "database", "model", "action", "d1", "d2")}
    modules = [
        assembly_module(ids["sources"], source_label, "Produces raw operational data.", True, "A data source is required.", [("raw_out", "Raw data")], []),
        assembly_module(ids["hdfs"], "Distributed Storage (HDFS)", "Stores replicated file blocks across the cluster.", True, "Distributed storage is required.", [("stored_out", "Stored data")], [("raw_in", "Raw data")]),
        assembly_module(ids["spark"], "Processing Engine (Spark)", "Processes prepared partitions at scale.", True, "A processing engine is required.", [("processed_out", "Processed data")], [("stored_in", "Stored data")]),
        assembly_module(ids["database"], database_label, "Organizes processed results for the required queries.", True, "A serving database is required for this reference flow.", [("organized_out", "Organized data")], [("processed_in", "Processed data")]),
        assembly_module(ids["model"], "Analytics / ML Model", "Produces a numeric prediction, label, or other insight.", True, "An analytics model is required.", [("insight_out", "Insight")], [("organized_in", "Organized data")]),
        assembly_module(ids["action"], dashboard_label, "Communicates the result and supports action.", True, "The result must reach an action or decision point.", [], [("insight_in", "Insight")]),
        assembly_module(ids["d1"], distractor_a, "Not part of this analytics reference flow.", False, "", [], []),
        assembly_module(ids["d2"], distractor_b, "Not part of this analytics reference flow.", False, "", [], []),
    ]
    required = [
        edge(ids["sources"], "raw_out", ids["hdfs"], "raw_in", "Sources feed distributed storage."),
        edge(ids["hdfs"], "stored_out", ids["spark"], "stored_in", "Stored partitions feed the processing engine."),
        edge(ids["spark"], "processed_out", ids["database"], "processed_in", "Processed results feed the serving database in this reference flow."),
        edge(ids["database"], "organized_out", ids["model"], "organized_in", "The model reads organized data."),
        edge(ids["model"], "insight_out", ids["action"], "insight_in", "The insight must reach a decision or action."),
    ]
    return {
        "instruction": instruction,
        "archetypeId": "bigdata-reference-flow",
        "modules": modules,
        "requiredEdges": required,
        "forbiddenEdges": [
            edge(ids["d1"], "", ids["model"], "organized_in", f"{distractor_a} is not a model input in this flow."),
            edge(ids["d2"], "", ids["action"], "insight_in", f"{distractor_b} is not the analytics action step."),
        ],
    }


def build_final_test():
    base = platform_payload("", "Data Sources", "Serving Database (SQL or Graph)", "Dashboard / Action", "Office Printer", "Coffee Machine", "Build one valid batch analytics reference flow.")
    base.update({"taskId": "assembly_bigdata_platform", "pointValue": FINAL_POINTS, "coachYarnNode": ""})
    return {
        "type": "assembly",
        "assemblyTask": base,
        "variants": [
            {"variantIndex": 1, "type": "assembly", "assemblyTask": platform_payload("v1_", "Machine Logs and Sensors", "Maintenance Serving Store", "Maintenance Alert / Action", "Wall Poster", "Break-room Kettle", "Build a valid maintenance-analytics reference flow.")},
            {"variantIndex": 2, "type": "assembly", "assemblyTask": platform_payload("v2_", "Quality Records and Images", "Quality Serving Store", "Quality Dashboard / Action", "Desk Calendar", "Stapler", "Build a valid quality-analytics reference flow.")},
        ],
    }


def build_objectives():
    tests = {}
    tests.update(build_choice_tests())
    tests.update(build_hotspot_tests())
    tests.update(build_sequence_tests())

    return [
        objective(
            "bigdata_5vs", 1, "Big Data - overview & the 5 Vs",
            "Explain what makes data a Big Data problem and interpret the five Vs.",
            "Chris: The five-V check is complete. Now move from describing a Big Data problem to the cluster storage and processing used to handle it.",
            [
                segment("bigdata_overview_5vs", "Big Data, analytics, and the five Vs", "Room_BigData_Topic_1_5Vs", "choice_bigdata_5vs"),
            ],
            [tests["choice_bigdata_5vs"]],
        ),
        objective(
            "bigdata_hadoop_spark", 2, "Storing & processing Big Data: Hadoop & Spark",
            "Explain clusters, HDFS, MapReduce, Spark, and the boundary between storage and processing.",
            "Chris: The distributed-processing checks are complete. Storage and processing have separate responsibilities; next choose a database model from the data shape and required query.",
            [
                segment("bigdata_hdfs", "Clusters, HDFS blocks, and replication", "Room_BigData_Topic_2_HDFS", "choice_bigdata_hdfs"),
                segment("bigdata_mapreduce", "MapReduce", "Room_BigData_Topic_2_MapReduce", "choice_bigdata_mapreduce"),
                segment("bigdata_spark", "Spark and iterative analytics", "Room_BigData_Topic_2_Spark", "choice_bigdata_spark"),
            ],
            [tests["choice_bigdata_hdfs"], tests["choice_bigdata_mapreduce"], tests["choice_bigdata_spark"]],
        ),
        objective(
            "bigdata_sql_nosql", 3, "Databases: SQL vs NoSQL",
            "Compare relational tables with key-value, document, column-family, and graph data models.",
            "Chris: The database-model checks are complete. Storage choices now follow data shape and query needs; next examine the relationship-first graph model in more detail.",
            [
                segment("bigdata_sql", "Relational SQL databases", "Room_BigData_Topic_3_SQL", "choice_bigdata_sql"),
                segment("bigdata_nosql", "NoSQL families and choosing a database model", "Room_BigData_Topic_3_NoSQL", "hotspot_bigdata_nosql_families"),
            ],
            [tests["choice_bigdata_sql"], tests["hotspot_bigdata_nosql_families"]],
        ),
        objective(
            "bigdata_graph", 4, "Graph databases & Neo4j",
            "Recognize nodes, relationships, properties, and relationship-heavy graph queries.",
            "Chris: The graph checks are complete. You can now recognize when connections are the data model; next follow ordinary records through the analytics lifecycle.",
            [
                segment("bigdata_graph_model", "Graph data model", "Room_BigData_Topic_4_Model", "choice_bigdata_graph_model"),
                segment("bigdata_graph_use", "When graph databases fit", "Room_BigData_Topic_4_Use", "choice_bigdata_graph_use"),
            ],
            [tests["choice_bigdata_graph_model"], tests["choice_bigdata_graph_use"]],
        ),
        objective(
            "bigdata_pipeline", 5, "The data analytics pipeline",
            "Trace data from a defined target through preparation, honest evaluation, deployment, and monitoring.",
            "Chris: The pipeline-order check is complete. The lifecycle protects data quality and honest evaluation; next decide what type of output the analysis must produce.",
            [
                segment("bigdata_pipeline_deploy", "Data quality, modeling, evaluation, deployment, and monitoring", "Room_BigData_Topic_5_Deploy", "sequence_bigdata_pipeline"),
            ],
            [tests["sequence_bigdata_pipeline"]],
        ),
        objective(
            "bigdata_tasks", 6, "Three analytics tasks",
            "Distinguish regression, classification, and clustering by their outputs and use of labels.",
            "Chris: The task-matching check is complete. The required output determines the task family; next compare models that predict continuous numeric values.",
            [
                segment("bigdata_task_compare", "Regression, classification, clustering, and task selection", "Room_BigData_Topic_6_Comparison", "hotspot_bigdata_tasks"),
            ],
            [tests["hotspot_bigdata_tasks"]],
        ),
        objective(
            "bigdata_regression_models", 7, "Regression models",
            "Compare Linear Regression, Random Forest, and XGBoost and use regression metrics.",
            "Chris: The regression checks are complete. Numeric models now have clear assumptions and error measures; classification uses related models but evaluates decisions about labels.",
            [
                segment("bigdata_xgboost_regression", "Linear Regression, Random Forest, and XGBoost", "Room_BigData_Topic_7_XGBoost", "choice_bigdata_tree_ensembles"),
                segment("bigdata_regression_metrics", "Regression metrics", "Room_BigData_Topic_7_Metrics", "choice_bigdata_regression_metric"),
            ],
            [tests["choice_bigdata_tree_ensembles"], tests["choice_bigdata_regression_metric"]],
        ),
        objective(
            "bigdata_classification_models", 8, "Classification models",
            "Compare Logistic Regression and tree classifiers and interpret classification metrics under imbalance.",
            "Chris: The classification checks are complete. Their results now include the cost of missed and false alerts; when labels are unavailable, clustering looks for structure without them.",
            [
                segment("bigdata_logistic", "Logistic Regression", "Room_BigData_Topic_8_Logistic", "choice_bigdata_logistic"),
                segment("bigdata_tree_classifiers", "Random Forest and XGBoost classifiers", "Room_BigData_Topic_8_Trees", "choice_bigdata_explainability"),
                segment("bigdata_classification_metrics", "Classification metrics", "Room_BigData_Topic_8_Metrics", "choice_bigdata_classification_metrics"),
                segment("bigdata_class_imbalance", "Class imbalance", "Room_BigData_Topic_8_Imbalance", "choice_bigdata_imbalance"),
            ],
            [tests["choice_bigdata_logistic"], tests["choice_bigdata_explainability"], tests["choice_bigdata_classification_metrics"], tests["choice_bigdata_imbalance"]],
        ),
        objective(
            "bigdata_clustering", 9, "Clustering - K-Means",
            "Run the K-Means cycle, scale features, read an elbow plot, and interpret clusters cautiously.",
            "Chris: The K-Means checks are complete. Clustering can expose candidate groups but cannot prove their meaning; next evaluate every model honestly on data it did not learn from.",
            [
                segment("bigdata_kmeans_steps", "K-Means steps", "Room_BigData_Topic_9_Steps", "sequence_bigdata_kmeans"),
                segment("bigdata_kmeans_scaling", "Feature scaling, choosing K, and interpreting groups", "Room_BigData_Topic_9_Scaling", "choice_bigdata_scaling"),
            ],
            [tests["sequence_bigdata_kmeans"], tests["choice_bigdata_scaling"]],
        ),
        objective(
            "bigdata_evaluation", 10, "Model evaluation & testing",
            "Use unseen data, recognize overfitting, and choose evaluation evidence for the task and risk.",
            "Chris: The evaluation check is complete. You can now separate trustworthy evidence from training feedback; next express the required result as a measurable analytics requirement.",
            [
                segment("bigdata_overfitting", "Honest evaluation, suitable metrics, and overfitting", "Room_BigData_Topic_10_Overfitting", "choice_bigdata_overfitting"),
            ],
            [tests["choice_bigdata_overfitting"]],
        ),
        objective(
            "bigdata_requirements", 11, "Deriving requirements (analytics)",
            "Write measurable analytics requirements and select tools from the data shape and question.",
            "Chris: The requirement and tool-selection checks are complete. The choices are explicit and testable; finish by assembling a concept-level reference data flow.",
            [
                segment("bigdata_requirement_definition", "Measurable analytics requirements", "Room_BigData_Topic_11_Requirement", "choice_bigdata_requirement"),
                segment("bigdata_tool_selection", "Selecting the analytics tool", "Room_BigData_Topic_11_Tools", "hotspot_bigdata_tool_selection"),
            ],
            [tests["choice_bigdata_requirement"], tests["hotspot_bigdata_tool_selection"]],
        ),
        objective(
            "bigdata_system_final", 0, "Final concept synthesis", "",
            "Chris: The final reference-flow check is complete. That concludes the Big Data concept synthesis; return to the mentor desk for the room close-out.",
            [segment("bigdata_system_final", "Big Data reference flow", "Room_BigData_Final_System", "assembly_bigdata_platform")],
            [build_final_test()],
            exclude=True,
        ),
    ]
