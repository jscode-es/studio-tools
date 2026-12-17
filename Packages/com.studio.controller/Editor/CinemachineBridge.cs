using System;
using System.Reflection;
using Studio.Runtime.Controller;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.PlayerControl
{
    /// <summary>
    /// The optional connection with Cinemachine. The rig lives in a package assembly that only exists when Cinemachine
    /// is installed, so it is found by name: without Cinemachine the module compiles and works the same.
    /// </summary>
    public static class CinemachineBridge
    {
        private const string RigTypeName = "Studio.Runtime.Controller.PlayerCinemachineRig, Studio.Runtime.Controller.Cinemachine";
        private const string BrainTypeName = "Unity.Cinemachine.CinemachineBrain, Unity.Cinemachine";

        /// <summary>True when Cinemachine is installed and the rig assembly has compiled.</summary>
        public static bool IsAvailable => Type.GetType(RigTypeName, false) != null && Type.GetType(BrainTypeName, false) != null;

        /// <summary>
        /// Gives the camera of a player to Cinemachine: a Cinemachine Camera that follows the pivot, a Brain on the
        /// camera object, and <see cref="PlayerCamera"/> reduced to reading the look input. One step of the Undo group
        /// that is already open.
        /// </summary>
        public static bool TryBuild(PlayerController player, PlayerCamera playerCamera, ControllerProfile profile, out string error)
        {
            error = null;
            var rigType = Type.GetType(RigTypeName, false);
            var brainType = Type.GetType(BrainTypeName, false);
            if (rigType == null || brainType == null)
            {
                error = "Cinemachine is not installed. Install com.unity.cinemachine 3.1 or newer from the Package Manager.";
                return false;
            }

            var build = rigType.GetMethod("Build", BindingFlags.Public | BindingFlags.Static);
            if (build == null)
            {
                error = "The Cinemachine rig has no Build method: the Character Controller package may be out of date.";
                return false;
            }

            var rigObject = build.Invoke(null, new object[] { player, playerCamera, profile }) as GameObject;
            if (rigObject == null)
            {
                error = "The Cinemachine camera could not be created.";
                return false;
            }

            Undo.RegisterCreatedObjectUndo(rigObject, "Create Cinemachine camera");
            if (playerCamera.GetComponent(brainType) == null)
            {
                Undo.AddComponent(playerCamera.gameObject, brainType);
            }

            Undo.RecordObject(playerCamera, "Hand the camera to Cinemachine");
            playerCamera.SetDrivesCamera(false);
            EditorUtility.SetDirty(playerCamera);
            return true;
        }
    }
}
