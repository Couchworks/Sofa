using Sofa.Contracts.Execution;

namespace Sofa.Flow.Diagnostics;

public static class PingAnswerHandler
{
    public static void Handle(PingAnswer answer, RoundTrips roundTrips, ILogger<PingAnswer> logger)
    {
        if (!roundTrips.Answer(answer.RoundTripId))
        {
            logger.LogWarning("The answer to a ping is for an unknown round trip {RoundTripId}", answer.RoundTripId);
        }
    }
}
