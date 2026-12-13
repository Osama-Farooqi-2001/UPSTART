import { useState, useEffect, useMemo } from "react";

import { useNavigate } from "react-router-dom";

import { fetchCurrentUser } from "../../src/api/authApi";

import { createPermissionChecker } from "../utils/rbac";



export function useDashboardAuth() {

  const navigate = useNavigate();

  const [token] = useState(() => localStorage.getItem("token"));

  const [role, setRole] = useState("...");

  const [username, setUsername] = useState("...");

  const [isSuperAdmin, setIsSuperAdmin] = useState(false);

  const [roleLoading, setRoleLoading] = useState(true);



  useEffect(() => {

    if (!token) {

      navigate("/login");

      return;

    }



    fetchCurrentUser()

      .then((data) => {

        const cleanRole = String(data.role ?? "User").replace(/"/g, "").trim();

        const cleanUsername = String(data.username ?? "User").trim();



        setRole(cleanRole);

        setUsername(cleanUsername);

        setIsSuperAdmin(data.isSuperAdmin ?? false);



        localStorage.setItem("role", cleanRole);

        localStorage.setItem("username", cleanUsername);

      })

      .catch((err) => {

        if (err.response?.status === 401) {

          localStorage.clear();

          navigate("/login");

          return;

        }



        console.error("/api/roles/me failed:", err);

        setRole((localStorage.getItem("role") ?? "User").replace(/"/g, "").trim());

        setUsername(localStorage.getItem("username") ?? "User");

      })

      .finally(() => setRoleLoading(false));

  }, [token, navigate]);



  const auth = useMemo(

    () => ({ token, role, username, isSuperAdmin, roleLoading }),

    [token, role, username, isSuperAdmin, roleLoading]

  );



  const rbac = useMemo(() => createPermissionChecker(auth), [auth]);



  const handleLogout = () => {

    localStorage.clear();

    navigate("/login");

  };



  return { ...auth, ...rbac, handleLogout };

}


