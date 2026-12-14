"use client";

import { useEffect } from "react";
import { useRouter } from "next/navigation";
import { Spinner } from "@/components/ui/Feedback";
import { useAuth } from "@/lib/auth";

/** "/" only sends the user to the right place. */
export default function HomePage() {
  const { status } = useAuth();
  const router = useRouter();

  useEffect(() => {
    if (status === "signed-in") router.replace("/dashboard");
    if (status === "signed-out") router.replace("/login");
  }, [status, router]);

  return <Spinner />;
}
