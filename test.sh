#!/bin/bash

case "${1:-unit}" in
    unit)
        dotnet test RobotStore.UnitTests.slnf
        ;;
    system)
        dotnet test RobotStore.SystemTests.slnf
        ;;
    all)
        dotnet test RobotStore.sln
        ;;
    *)
        echo "Usage: $0 [unit|system|all]"
        exit 1
        ;;
esac