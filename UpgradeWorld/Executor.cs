using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
namespace UpgradeWorld;

public static class Executor
{
  private static readonly List<ExecutedOperation> operations = [];
  private static Coroutine? executionCoroutine;
  private static MonoBehaviour? context;
  private static ExecutedOperation? hintOperation;
  public static void SetUser(ZRpc? user)
  {
    foreach (var operation in operations) operation.User = user;
  }
  public static void SetContext(MonoBehaviour context)
  {
    Executor.context = context;
  }

  public static void StartExecution()
  {
    if (context == null) throw new Exception("Executor context is not set. Call Executor.SetContext from a MonoBehaviour before starting execution.");
    if (executionCoroutine != null) return;
    executionCoroutine = context.StartCoroutine(ExecuteCoroutine());
    // Execute could finish before executionCoroutine is assigned.
    if (operations.Count == 0)
      Stop();
  }

  public static void StopExecution()
  {
    operations.Clear();
    // Needed to indicate end of generation for some mods.
    if (Hud.instance)
      Hud.instance.m_loadingIndicator.SetShowProgress(false);

    if (executionCoroutine != null) Stop();
    Zones.ReleaseTemporaryZones();
  }

  private static void Stop()
  {
    if (context == null) throw new Exception("Executor context is not set. Call Executor.SetContext from a MonoBehaviour before stopping execution.");
    if (executionCoroutine != null) context.StopCoroutine(executionCoroutine);
    executionCoroutine = null;
  }

  public static void AddOperation(ExecutedOperation operation, bool autoStart)
  {
    bool start = Settings.AutoStart || autoStart;
    if (!operation.Init())
      return;
    operations.Add(operation);

    if (!start)
      hintOperation = operation;
    else if (executionCoroutine == null)
      StartExecution();
  }

  public static void PrintHint()
  {
    var operation = hintOperation;
    if (operation == null) return;
    hintOperation = null;
    if (executionCoroutine == null && operations.Count > 0)
      operation.Print(Helper.GetStartMessage(), false);
  }

  public static List<ExecutedOperation> GetOperations()
  {
    return operations;
  }

  private static IEnumerator ExecuteCoroutine()
  {
    var sw = Stopwatch.StartNew();
    try
    {
      while (operations.Count > 0)
      {
        sw.Restart();
        var operation = operations[0];
        yield return operation.Execute(sw);
        // If operation fails, probably good idea to stop everything.
        if (operation.ExecutionFailed)
        {
          operations.Clear();
          break;
        }
        operations.Remove(operation);
      }
    }
    finally
    {
      sw.Stop();
      StopExecution();
    }
  }
  public const long ProgressMin = 100; // 0.1 seconds
  public const int ZdoMaxUpdates = 10000;
}