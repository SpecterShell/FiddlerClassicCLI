// Verifies breakpoint matching, sequence-safe waiting, header updates, and pending lifecycle without live Fiddler UI.
using System.Collections.Concurrent;
using System.Reflection;
using FiddlerClassicCLI.Bridge;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Bridge.Tests;

public sealed class BreakpointControllerTests
{
    [Fact]
    public void HeaderMatchingRejectsMissingHeadersAndEvaluatesDuplicateOccurrences()
    {
        var headers = new FakeBreakpointHeaders();
        headers.Add("X-Empty", string.Empty);
        headers.Add("X-Multi", "first-value");
        headers.Add("x-multi", "Second-Target-Value");

        // Missing header must never match even though Fiddler's indexer returns empty string.
        Assert.Equal(string.Empty, headers.GetFirst("X-Missing"));
        Assert.False(BreakpointController.HeaderCollectionMatches(headers, "X-Missing", null));
        Assert.False(BreakpointController.HeaderCollectionMatches(headers, "X-Missing", string.Empty));
        Assert.False(BreakpointController.HeaderCollectionMatches(null, "X-Empty", null));

        // Present empty header matches both presence-only (null) and empty substring checks.
        Assert.True(BreakpointController.HeaderCollectionMatches(headers, "X-Empty", null));
        Assert.True(BreakpointController.HeaderCollectionMatches(headers, "x-empty", string.Empty));

        // Duplicate headers match across all occurrences and mixed casing.
        Assert.True(BreakpointController.HeaderCollectionMatches(headers, "X-Multi", "target"));
        Assert.False(BreakpointController.HeaderCollectionMatches(headers, "X-Multi", "absent"));
    }

    [Fact]
    public void OneShotHeaderArmIsNotConsumedByTrafficMissingTheHeader()
    {
        using var controller = CreateController();
        controller.Arm(new ArmBreakpointRequest
        {
            Stage = BreakpointStages.Request,
            OneShot = true,
            HoldMilliseconds = 5000,
            Filter = new BreakpointFilterDto { HeaderName = "X-Trace-Id" }
        });

        var missingHeaderSession = new FakeBreakpointSession(1);
        missingHeaderSession.FakeRequestHeaders!.Add("Host", "example.test");

        Assert.False(controller.TryArmSession(missingHeaderSession, BreakpointStages.Request));
        Assert.Null(missingHeaderSession.GetFlag("x-breakrequest"));
        Assert.Single(controller.ListArms().Arms);

        var matchingSession = new FakeBreakpointSession(2);
        matchingSession.FakeRequestHeaders!.Add("x-trace-id", string.Empty);

        Assert.True(controller.TryArmSession(matchingSession, BreakpointStages.Request));
        Assert.Equal("FiddlerClassicCLI", matchingSession.GetFlag("x-breakrequest"));
        Assert.Empty(controller.ListArms().Arms);
    }

    [Fact]
    public void ApplyHeadersReplacesExistingNamesAndPreservesDuplicateCallerValuesInOrder()
    {
        var headers = new FakeBreakpointHeaders();
        headers.Add("Set-Cookie", "old=1");
        headers.Add("X-Keep", "unchanged");
        headers.Add("X-Remove", "gone");

        BreakpointController.ApplyHeaders(
            headers,
            new[]
            {
                new HeaderDto { Name = "Set-Cookie", Value = "a=1" },
                new HeaderDto { Name = "Set-Cookie", Value = "b=2" },
                new HeaderDto { Name = "X-Added", Value = "yes" }
            },
            new[] { "X-Remove" });

        var cookies = Enumerable.Range(0, headers.Count)
            .Where(index => string.Equals(headers.GetName(index), "Set-Cookie", StringComparison.OrdinalIgnoreCase))
            .Select(headers.GetValue)
            .ToArray();
        Assert.Equal(new[] { "a=1", "b=2" }, cookies);
        Assert.Equal("unchanged", headers.GetFirst("X-Keep"));
        Assert.Equal("yes", headers.GetFirst("X-Added"));
        Assert.False(BreakpointController.HeaderCollectionMatches(headers, "X-Remove", null));
    }

    [Fact]
    public void UpdateRejectsMissingStageHeadersBeforeMutatingAnyOtherField()
    {
        using var controller = CreateController();

        var requestSession = new FakeBreakpointSession(10)
        {
            State = BreakpointController.BreakpointSessionState.HandTamperRequest,
            RequestMethod = "GET",
            FullUrl = "https://example.test/original",
            FakeRequestHeaders = null
        };
        controller.AddPending(requestSession, BreakpointStages.Request);
        var reqBp = Assert.Single(controller.ListPending(new ListPendingBreakpointsRequest()).Breakpoints);

        var reqError = Assert.Throws<BridgeOperationException>(() => controller.Update(new UpdateBreakpointRequest
        {
            BreakpointId = reqBp.BreakpointId,
            Method = "POST",
            Url = "https://example.test/mutated",
            SetHeaders = new List<HeaderDto> { new HeaderDto { Name = "X-Test", Value = "1" } }
        }));
        Assert.Equal(ErrorCodes.Conflict, reqError.Code);
        Assert.Equal("GET", requestSession.RequestMethod);
        Assert.Equal("https://example.test/original", requestSession.FullUrl);

        var responseSession = new FakeBreakpointSession(11)
        {
            State = BreakpointController.BreakpointSessionState.HandTamperResponse,
            ResponseCode = 200,
            FakeResponseHeaders = null
        };
        controller.AddPending(responseSession, BreakpointStages.Response);
        var respBp = controller.ListPending(new ListPendingBreakpointsRequest { SessionId = 11 }).Breakpoints.Single();

        var respError = Assert.Throws<BridgeOperationException>(() => controller.Update(new UpdateBreakpointRequest
        {
            BreakpointId = respBp.BreakpointId,
            StatusCode = 500,
            BodyBase64 = Convert.ToBase64String(new byte[] { 1, 2, 3 })
        }));
        Assert.Equal(ErrorCodes.Conflict, respError.Code);
        Assert.Null(responseSession.ResponseBodyBytes);
    }

    [Fact]
    public void UpdateRejectsMissingStageHeadersForSingleFieldUpdates()
    {
        using var controller = CreateController();

        var requestSession = new FakeBreakpointSession(12)
        {
            State = BreakpointController.BreakpointSessionState.HandTamperRequest,
            RequestMethod = "GET",
            FullUrl = "https://example.test/original",
            FakeRequestHeaders = null
        };
        controller.AddPending(requestSession, BreakpointStages.Request);
        var reqBp = controller.ListPending(new ListPendingBreakpointsRequest { SessionId = 12 }).Breakpoints.Single();

        // Method-only update must reject missing RequestHeaders without mutating RequestMethod.
        var methodError = Assert.Throws<BridgeOperationException>(() => controller.Update(new UpdateBreakpointRequest
        {
            BreakpointId = reqBp.BreakpointId,
            Method = "POST"
        }));
        Assert.Equal(ErrorCodes.Conflict, methodError.Code);
        Assert.Equal("GET", requestSession.RequestMethod);

        // URL-only update must reject missing RequestHeaders without mutating FullUrl.
        var urlError = Assert.Throws<BridgeOperationException>(() => controller.Update(new UpdateBreakpointRequest
        {
            BreakpointId = reqBp.BreakpointId,
            Url = "https://example.test/changed"
        }));
        Assert.Equal(ErrorCodes.Conflict, urlError.Code);
        Assert.Equal("https://example.test/original", requestSession.FullUrl);

        // Request-body-only update must reject missing RequestHeaders without writing RequestBody.
        var reqBodyError = Assert.Throws<BridgeOperationException>(() => controller.Update(new UpdateBreakpointRequest
        {
            BreakpointId = reqBp.BreakpointId,
            BodyBase64 = Convert.ToBase64String(new byte[] { 10, 20 })
        }));
        Assert.Equal(ErrorCodes.Conflict, reqBodyError.Code);
        Assert.Null(requestSession.RequestBodyBytes);

        // Response-body-only update must reject missing ResponseHeaders without writing ResponseBody.
        var responseSession = new FakeBreakpointSession(13)
        {
            State = BreakpointController.BreakpointSessionState.HandTamperResponse,
            ResponseCode = 200,
            FakeResponseHeaders = null
        };
        controller.AddPending(responseSession, BreakpointStages.Response);
        var respBp = controller.ListPending(new ListPendingBreakpointsRequest { SessionId = 13 }).Breakpoints.Single();

        var respBodyError = Assert.Throws<BridgeOperationException>(() => controller.Update(new UpdateBreakpointRequest
        {
            BreakpointId = respBp.BreakpointId,
            BodyBase64 = Convert.ToBase64String(new byte[] { 30, 40 })
        }));
        Assert.Equal(ErrorCodes.Conflict, respBodyError.Code);
        Assert.Null(responseSession.ResponseBodyBytes);
    }

    [Fact]
    public async Task WaitDoesNotMissPauseInsertedBetweenInspectionAndMonitorWait()
    {
        using var inspectionFinished = new ManualResetEventSlim(false);
        using var pauseInserted = new ManualResetEventSlim(false);
        var inspectionCount = 0;

        using var controller = CreateController(invokeUi: action =>
        {
            var result = action();
            if (Interlocked.Increment(ref inspectionCount) == 1)
            {
                inspectionFinished.Set();
                Assert.True(pauseInserted.Wait(TimeSpan.FromSeconds(5)));
            }

            return result;
        });

        var waitTask = Task.Run(() => controller.Wait(new WaitForBreakpointRequest
        {
            AfterSequence = 0,
            TimeoutMilliseconds = 5000
        }), TestContext.Current.CancellationToken);

        Assert.True(inspectionFinished.Wait(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));

        var session = new FakeBreakpointSession(42)
        {
            State = BreakpointController.BreakpointSessionState.HandTamperRequest,
            RequestMethod = "GET",
            FullUrl = "https://example.test/raced"
        };
        controller.AddPending(session, BreakpointStages.Request);
        pauseInserted.Set();

        var completed = await Task.WhenAny(waitTask, Task.Delay(TimeSpan.FromSeconds(3), TestContext.Current.CancellationToken));
        Assert.Same(waitTask, completed);

        var response = await waitTask;
        Assert.True(response.Matched);
        Assert.NotNull(response.Breakpoint);
        Assert.Equal(42, response.Breakpoint!.SessionId);
    }

    [Fact]
    public void WaitReturnsInspectedSequenceCursorOnTimeout()
    {
        using var controller = CreateController();

        var result = controller.Wait(new WaitForBreakpointRequest
        {
            AfterSequence = 0,
            TimeoutMilliseconds = 50
        });
        Assert.False(result.Matched);
        Assert.Equal(0, result.LatestSequence);

        // Add a response pause while waiting only for request stage; cursor reflects inspected sequence.
        var responseSession = new FakeBreakpointSession(50)
        {
            State = BreakpointController.BreakpointSessionState.HandTamperResponse
        };
        controller.AddPending(responseSession, BreakpointStages.Response);

        var timedOut = controller.Wait(new WaitForBreakpointRequest
        {
            AfterSequence = 0,
            Stage = BreakpointStages.Request,
            TimeoutMilliseconds = 50
        });
        Assert.False(timedOut.Matched);
        Assert.Equal(1, timedOut.LatestSequence);
    }

    [Fact]
    public void WaitRespectsDeadlineUnderSustainedUnrelatedTraffic()
    {
        var inspectionCount = 0;
        var nextSessionId = 200;
        FakeBreakpointSession? previousSession = null;
        BreakpointController? controller = null;
        controller = CreateController(invokeUi: action =>
        {
            var result = action();
            Interlocked.Increment(ref inspectionCount);
            if (previousSession != null)
            {
                previousSession.State = BreakpointController.BreakpointSessionState.Other;
                controller!.HandleStateChanged(
                    previousSession,
                    BreakpointController.BreakpointSessionState.HandTamperResponse,
                    BreakpointController.BreakpointSessionState.Other);
            }

            // Insert a fresh unrelated response pause after every inspection so _sequence climbs past MaxPendingBreakpoints.
            previousSession = new FakeBreakpointSession(Interlocked.Increment(ref nextSessionId))
            {
                State = BreakpointController.BreakpointSessionState.HandTamperResponse
            };
            controller!.AddPending(previousSession, BreakpointStages.Response);
            return result;
        });

        using (controller)
        {
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            var response = controller.Wait(new WaitForBreakpointRequest
            {
                AfterSequence = 0,
                Stage = BreakpointStages.Request,
                TimeoutMilliseconds = 80
            });
            stopwatch.Stop();

            Assert.False(response.Matched);
            Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(2), $"Wait exceeded deadline: {stopwatch.Elapsed}.");
            Assert.True(inspectionCount >= 2, $"Expected repeated inspections under churn, got {inspectionCount}.");
            // LatestSequence reflects the last inspected sequence (one less than the post-inspection insert).
            Assert.Equal(inspectionCount - 1, response.LatestSequence);
        }
    }

    [Fact]
    public async Task WaitThrowsUnavailableWhenControllerDisposes()
    {
        using var enteredFirstInspect = new ManualResetEventSlim(false);
        var controller = CreateController(invokeUi: action =>
        {
            var result = action();
            enteredFirstInspect.Set();
            return result;
        });

        var waitTask = Task.Run(() => controller.Wait(new WaitForBreakpointRequest
        {
            AfterSequence = 0,
            TimeoutMilliseconds = 10000
        }), TestContext.Current.CancellationToken);

        Assert.True(enteredFirstInspect.Wait(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        await Task.Delay(25, TestContext.Current.CancellationToken);
        controller.Dispose();

        var error = await Assert.ThrowsAsync<BridgeOperationException>(() => waitTask);
        Assert.Equal(ErrorCodes.Unavailable, error.Code);
    }

    [Fact]
    public void CompletePreservesPendingEntryWhenAbortThrowsWhileStillPausedAndRemovesIfStateChanged()
    {
        var shouldTransitionBeforeThrow = false;
        using var controller = CreateController(abortSession: session =>
        {
            if (shouldTransitionBeforeThrow)
            {
                ((FakeBreakpointSession)session).State = BreakpointController.BreakpointSessionState.Aborted;
            }

            throw new InvalidOperationException("synthetic abort failure");
        });

        var stillPausedSession = new FakeBreakpointSession(61)
        {
            State = BreakpointController.BreakpointSessionState.HandTamperRequest
        };
        controller.AddPending(stillPausedSession, BreakpointStages.Request);
        var bp1 = Assert.Single(controller.ListPending(new ListPendingBreakpointsRequest()).Breakpoints);

        Assert.Throws<InvalidOperationException>(() => controller.Abort(new BreakpointActionRequest
        {
            BreakpointId = bp1.BreakpointId,
            Confirm = true
        }));
        // Still paused: entry must remain available so caller can retry or resume.
        Assert.Single(controller.ListPending(new ListPendingBreakpointsRequest()).Breakpoints);

        // If native abort changed state before throwing, do not retain a dead entry.
        shouldTransitionBeforeThrow = true;
        Assert.Throws<InvalidOperationException>(() => controller.Abort(new BreakpointActionRequest
        {
            BreakpointId = bp1.BreakpointId,
            Confirm = true
        }));
        Assert.Empty(controller.ListPending(new ListPendingBreakpointsRequest()).Breakpoints);
    }

    [Fact]
    public void TerminalStateTransitionsAndDisposeCleanUpManagedPausesWhilePreservingManualPauses()
    {
        var resumedIds = new ConcurrentBag<int>();
        var controller = CreateController(resumeSession: session => resumedIds.Add(session.Id));

        var doneSession = new FakeBreakpointSession(71) { State = BreakpointController.BreakpointSessionState.HandTamperRequest };
        controller.HandleStateChanged(doneSession, BreakpointController.BreakpointSessionState.Other, BreakpointController.BreakpointSessionState.HandTamperRequest);
        Assert.Single(controller.ListPending(new ListPendingBreakpointsRequest()).Breakpoints);

        doneSession.State = BreakpointController.BreakpointSessionState.Aborted;
        controller.HandleStateChanged(doneSession, BreakpointController.BreakpointSessionState.HandTamperRequest, BreakpointController.BreakpointSessionState.Aborted);
        Assert.Empty(controller.ListPending(new ListPendingBreakpointsRequest()).Breakpoints);

        // Managed pause vs manual pause on Dispose().
        var managedSession = new FakeBreakpointSession(72) { State = BreakpointController.BreakpointSessionState.HandTamperRequest };
        managedSession.SetFlag("x-fiddler-classic-cli-request-arm", "arm-1");
        managedSession.SetFlag("x-fiddler-classic-cli-request-hold", "60000");
        var manualSession = new FakeBreakpointSession(73) { State = BreakpointController.BreakpointSessionState.HandTamperRequest };

        controller.AddPending(managedSession, BreakpointStages.Request);
        controller.AddPending(manualSession, BreakpointStages.Request);
        Assert.Equal(2, controller.ListPending(new ListPendingBreakpointsRequest()).Breakpoints.Count);

        controller.Dispose();

        Assert.Contains(72, resumedIds);
        Assert.DoesNotContain(73, resumedIds);
    }

    [Fact]
    public void ResumeRetainsEntryUntilStateDepartsAndRemovesImmediatelyWhenStateChanges()
    {
        var transitionOnResume = false;
        var resumedIds = new ConcurrentBag<int>();
        var controller = CreateController(resumeSession: session =>
        {
            resumedIds.Add(session.Id);
            if (transitionOnResume)
            {
                ((FakeBreakpointSession)session).State = BreakpointController.BreakpointSessionState.Other;
            }
        });

        // Case 1: ThreadResume() returns normally without changing State yet (async transition or silent no-op).
        var slowSession = new FakeBreakpointSession(81)
        {
            State = BreakpointController.BreakpointSessionState.HandTamperRequest
        };
        controller.AddPending(slowSession, BreakpointStages.Request);
        var slowBp = Assert.Single(controller.ListPending(new ListPendingBreakpointsRequest { SessionId = 81 }).Breakpoints);

        var slowResult = controller.Resume(new BreakpointActionRequest { BreakpointId = slowBp.BreakpointId });
        Assert.Equal("resumed", slowResult.Action);
        Assert.Single(controller.ListPending(new ListPendingBreakpointsRequest { SessionId = 81 }).Breakpoints);

        // Once Fiddler later transitions the session out of HandTamperRequest, tracking removes it authoritatively.
        slowSession.State = BreakpointController.BreakpointSessionState.Other;
        controller.HandleStateChanged(
            slowSession,
            BreakpointController.BreakpointSessionState.HandTamperRequest,
            BreakpointController.BreakpointSessionState.Other);
        Assert.Empty(controller.ListPending(new ListPendingBreakpointsRequest { SessionId = 81 }).Breakpoints);

        // Case 2: Managed pause whose Resume returned normally without departing is still recovered on Dispose().
        var stuckManagedSession = new FakeBreakpointSession(82)
        {
            State = BreakpointController.BreakpointSessionState.HandTamperRequest
        };
        stuckManagedSession.SetFlag("x-fiddler-classic-cli-request-arm", "arm-stuck");
        stuckManagedSession.SetFlag("x-fiddler-classic-cli-request-hold", "60000");
        controller.AddPending(stuckManagedSession, BreakpointStages.Request);
        var stuckBp = Assert.Single(controller.ListPending(new ListPendingBreakpointsRequest { SessionId = 82 }).Breakpoints);
        controller.Resume(new BreakpointActionRequest { BreakpointId = stuckBp.BreakpointId });
        Assert.Single(controller.ListPending(new ListPendingBreakpointsRequest { SessionId = 82 }).Breakpoints);

        // Case 3: When ThreadResume() immediately departs the pause state, pending entry is removed right away.
        transitionOnResume = true;
        var immediateSession = new FakeBreakpointSession(83)
        {
            State = BreakpointController.BreakpointSessionState.HandTamperRequest
        };
        controller.AddPending(immediateSession, BreakpointStages.Request);
        var immediateBp = Assert.Single(controller.ListPending(new ListPendingBreakpointsRequest { SessionId = 83 }).Breakpoints);
        controller.Resume(new BreakpointActionRequest { BreakpointId = immediateBp.BreakpointId });
        Assert.Empty(controller.ListPending(new ListPendingBreakpointsRequest { SessionId = 83 }).Breakpoints);

        controller.Dispose();
        Assert.Equal(2, resumedIds.Count(id => id == 82));
    }

    [Fact]
    public void TryArmSessionReturnsFalseWithoutWritingFlagsAfterDispose()
    {
        var controller = CreateController();
        controller.Arm(new ArmBreakpointRequest
        {
            Stage = BreakpointStages.Request,
            OneShot = false,
            HoldMilliseconds = 5000
        });
        controller.Dispose();

        var session = new FakeBreakpointSession(91);
        Assert.False(controller.TryArmSession(session, BreakpointStages.Request));
        Assert.Null(session.GetFlag("x-breakrequest"));
        Assert.Null(session.GetFlag("x-fiddler-classic-cli-request-arm"));
        Assert.Null(session.GetFlag("x-fiddler-classic-cli-request-hold"));
    }

    [Fact]
    public void UnloadCleansUpArmedSessionsAcrossPrePausePendingAndLateAddPendingRaces()
    {
        var resumedIds = new ConcurrentBag<int>();
        FakeBreakpointSession? latePauseSession = null;
        FakeBreakpointSession? manualLateSession = null;
        BreakpointController? controller = null;
        var injectedLateAddPending = 0;

        controller = CreateController(
            invokeUi: action =>
            {
                // On Dispose()'s UI cleanup pass, simulate a Bridge-armed session and an unrelated manual pause
                // both reaching AddPending after _disposed was set and before Dispose()'s UI pass resumes armed entries.
                if (latePauseSession != null && Interlocked.Exchange(ref injectedLateAddPending, 1) == 0)
                {
                    controller!.AddPending(latePauseSession, BreakpointStages.Request);
                    controller!.AddPending(manualLateSession!, BreakpointStages.Request);
                }

                return action();
            },
            resumeSession: session => resumedIds.Add(session.Id));

        controller.Arm(new ArmBreakpointRequest
        {
            Stage = BreakpointStages.Request,
            OneShot = false,
            HoldMilliseconds = 30000
        });

        // 1. Armed session not yet in hand-tamper state: Dispose() clears x-breakrequest directly.
        var prePauseSession = new FakeBreakpointSession(101) { State = BreakpointController.BreakpointSessionState.Other };
        Assert.True(controller.TryArmSession(prePauseSession, BreakpointStages.Request));
        Assert.Equal("FiddlerClassicCLI", prePauseSession.GetFlag("x-breakrequest"));

        // 2. Armed session enters HandTamperRequest, Dispose() runs before AddPending registers it:
        //    Dispose() resumes once, and subsequent late AddPending must not double-resume.
        var racedBeforeAddPending = new FakeBreakpointSession(102) { State = BreakpointController.BreakpointSessionState.Other };
        Assert.True(controller.TryArmSession(racedBeforeAddPending, BreakpointStages.Request));
        racedBeforeAddPending.State = BreakpointController.BreakpointSessionState.HandTamperRequest;

        // 3. Armed session enters HandTamperRequest and hits AddPending after _disposed=true but before Dispose() UI cleanup:
        //    AddPending resumes once, and Dispose() UI cleanup must not double-resume.
        latePauseSession = new FakeBreakpointSession(103) { State = BreakpointController.BreakpointSessionState.Other };
        Assert.True(controller.TryArmSession(latePauseSession, BreakpointStages.Request));
        latePauseSession.State = BreakpointController.BreakpointSessionState.HandTamperRequest;

        // 4. Unrelated manual pause arriving in AddPending after _disposed=true must remain untouched.
        manualLateSession = new FakeBreakpointSession(104) { State = BreakpointController.BreakpointSessionState.HandTamperRequest };

        controller.Dispose();

        // Late AddPending arriving after Dispose() completes for session 102 must also not double-resume.
        controller.AddPending(racedBeforeAddPending, BreakpointStages.Request);

        Assert.Null(prePauseSession.GetFlag("x-breakrequest"));
        Assert.DoesNotContain(101, resumedIds);
        Assert.Equal(1, resumedIds.Count(id => id == 102));
        Assert.Equal(1, resumedIds.Count(id => id == 103));
        Assert.DoesNotContain(104, resumedIds);
    }

    [Fact]
    public void UnloadPreservesForeignOrReplacedBreakFlagsForRequestAndResponseStages()
    {
        var resumedIds = new ConcurrentBag<int>();
        var controller = CreateController(resumeSession: session => resumedIds.Add(session.Id));

        controller.Arm(new ArmBreakpointRequest
        {
            Stage = BreakpointStages.Request,
            OneShot = false,
            HoldMilliseconds = 30000
        });
        controller.Arm(new ArmBreakpointRequest
        {
            Stage = BreakpointStages.Response,
            OneShot = false,
            HoldMilliseconds = 30000
        });

        // Bridge arms request, then another extension replaces x-breakrequest with its own marker.
        var replacedRequest = new FakeBreakpointSession(111) { State = BreakpointController.BreakpointSessionState.Other };
        Assert.True(controller.TryArmSession(replacedRequest, BreakpointStages.Request));
        Assert.Equal("FiddlerClassicCLI", replacedRequest.GetFlag("x-breakrequest"));
        replacedRequest.SetFlag("x-breakrequest", "OtherExtension");

        // Bridge arms response, then another extension replaces x-breakresponse with its own marker.
        var replacedResponse = new FakeBreakpointSession(112) { State = BreakpointController.BreakpointSessionState.Other };
        Assert.True(controller.TryArmSession(replacedResponse, BreakpointStages.Response));
        Assert.Equal("FiddlerClassicCLI", replacedResponse.GetFlag("x-breakresponse"));
        replacedResponse.SetFlag("x-breakresponse", "CustomScript");

        // Control: Bridge-owned response break flag that was NOT replaced is still removed on unload.
        var ownedResponse = new FakeBreakpointSession(113) { State = BreakpointController.BreakpointSessionState.Other };
        Assert.True(controller.TryArmSession(ownedResponse, BreakpointStages.Response));
        Assert.Equal("FiddlerClassicCLI", ownedResponse.GetFlag("x-breakresponse"));

        // Replaced request flag that already entered HandTamperRequest must not be resumed by Bridge unload.
        var replacedPausedRequest = new FakeBreakpointSession(114) { State = BreakpointController.BreakpointSessionState.Other };
        Assert.True(controller.TryArmSession(replacedPausedRequest, BreakpointStages.Request));
        replacedPausedRequest.SetFlag("x-breakrequest", "OtherExtension");
        replacedPausedRequest.State = BreakpointController.BreakpointSessionState.HandTamperRequest;

        controller.Dispose();

        // Late AddPending with a replaced foreign break flag must also leave the foreign pause untouched.
        controller.AddPending(replacedPausedRequest, BreakpointStages.Request);

        Assert.Equal("OtherExtension", replacedRequest.GetFlag("x-breakrequest"));
        Assert.Equal("CustomScript", replacedResponse.GetFlag("x-breakresponse"));
        Assert.Null(ownedResponse.GetFlag("x-breakresponse"));
        Assert.Equal("OtherExtension", replacedPausedRequest.GetFlag("x-breakrequest"));
        Assert.Empty(resumedIds);
    }

    [Fact]
    public async Task ReplacedBreakFlagIsPreservedAcrossHoldTimeoutAndPendingLimit()
    {
        var resumedIds = new List<int>();
        using var controller = CreateController(resumeSession: session => resumedIds.Add(session.Id));
        controller.Arm(new ArmBreakpointRequest
        {
            Stage = BreakpointStages.Request,
            OneShot = false,
            HoldMilliseconds = 40
        });

        // Foreign replacement after entering HandTamperRequest prevents hold-timeout auto-resume
        // and clears stale managed metadata while keeping the pause visible.
        var session = new FakeBreakpointSession(501) { State = BreakpointController.BreakpointSessionState.Other };
        Assert.True(controller.TryArmSession(session, BreakpointStages.Request));
        session.State = BreakpointController.BreakpointSessionState.HandTamperRequest;
        controller.AddPending(session, BreakpointStages.Request);
        session.SetFlag("x-breakrequest", "ForeignRule");

        await Task.Delay(120, TestContext.Current.CancellationToken);
        Assert.Empty(resumedIds);
        var pending = controller.ListPending(new ListPendingBreakpointsRequest());
        var entry = Assert.Single(pending.Breakpoints, candidate => candidate.SessionId == 501);
        Assert.False(entry.IsManaged);
        Assert.Null(entry.ExpiresAtUtc);
        Assert.Null(entry.ArmId);

        // Fill pending slots up to MaxPendingBreakpoints, then confirm a newly paused session
        // whose native break flag was replaced before AddPending is NOT auto-resumed on limit overflow.
        for (var i = 1; i < ProtocolConstants.MaxPendingBreakpoints; i++)
        {
            var filler = new FakeBreakpointSession(600 + i)
            {
                State = BreakpointController.BreakpointSessionState.HandTamperRequest
            };
            controller.AddPending(filler, BreakpointStages.Request);
        }

        var overflowSession = new FakeBreakpointSession(999) { State = BreakpointController.BreakpointSessionState.Other };
        Assert.True(controller.TryArmSession(overflowSession, BreakpointStages.Request));
        overflowSession.SetFlag("x-breakrequest", "ForeignRule");
        overflowSession.State = BreakpointController.BreakpointSessionState.HandTamperRequest;
        controller.AddPending(overflowSession, BreakpointStages.Request);

        Assert.Empty(resumedIds);
    }

    private static BreakpointController CreateController(
        Func<Func<object?>, object?>? invokeUi = null,
        Action<BreakpointController.IBreakpointSession>? resumeSession = null,
        Action<BreakpointController.IBreakpointSession>? abortSession = null,
        Action<string>? log = null)
    {
        return new BreakpointController(
            subscribeToFiddler: false,
            invokeUi: invokeUi ?? (action => action()),
            resumeSession: resumeSession ?? (_ => { }),
            abortSession: abortSession,
            log: log ?? (_ => { }));
    }

    private sealed class FakeBreakpointHeaders : BreakpointController.IBreakpointHeaders
    {
        private readonly List<KeyValuePair<string, string>> _items = new List<KeyValuePair<string, string>>();

        public int Count => _items.Count;
        public string? StatusDescription { get; private set; }
        public int LastStatusCode { get; private set; }

        public string GetName(int index) => _items[index].Key;
        public string GetValue(int index) => _items[index].Value;

        // Mirrors Fiddler's HTTPHeaders[string] indexer returning empty string when absent.
        public string? GetFirst(string name)
        {
            foreach (var pair in _items)
            {
                if (string.Equals(pair.Key, name, StringComparison.OrdinalIgnoreCase))
                {
                    return pair.Value;
                }
            }

            return string.Empty;
        }

        public void SetStatus(int statusCode, string description)
        {
            LastStatusCode = statusCode;
            StatusDescription = description;
        }

        public void Remove(string name)
        {
            _items.RemoveAll(pair => string.Equals(pair.Key, name, StringComparison.OrdinalIgnoreCase));
        }

        public void Add(string name, string value)
        {
            _items.Add(new KeyValuePair<string, string>(name, value));
        }
    }

    private sealed class FakeBreakpointSession : BreakpointController.IBreakpointSession
    {
        private readonly Dictionary<string, string> _flags = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public FakeBreakpointSession(int id)
        {
            Id = id;
        }

        public int Id { get; }
        public BreakpointController.BreakpointSessionState State { get; set; }
        public string StateName => State.ToString();
        public string? RequestMethod { get; set; } = "GET";
        public string? Hostname { get; set; } = "example.test";
        public string? FullUrl { get; set; } = "https://example.test/";
        public string? LocalProcess { get; set; } = "test:1";
        public int ResponseCode { get; set; } = 200;
        public FakeBreakpointHeaders? FakeRequestHeaders { get; set; } = new FakeBreakpointHeaders();
        public FakeBreakpointHeaders? FakeResponseHeaders { get; set; } = new FakeBreakpointHeaders();
        public BreakpointController.IBreakpointHeaders? RequestHeaders => FakeRequestHeaders;
        public BreakpointController.IBreakpointHeaders? ResponseHeaders => FakeResponseHeaders;
        public byte[]? RequestBodyBytes { get; private set; }
        public byte[]? ResponseBodyBytes { get; private set; }
        public byte[] RequestBody { set => RequestBodyBytes = value; }
        public byte[] ResponseBody { set => ResponseBodyBytes = value; }

        public string? GetFlag(string name) => _flags.TryGetValue(name, out var value) ? value : null;
        public void SetFlag(string name, string value) => _flags[name] = value;
        public void RemoveFlag(string name) => _flags.Remove(name);
        public void ThreadResume() { }
        public void Abort(MethodInfo abortMethod) { }
    }
}
